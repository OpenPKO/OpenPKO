using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Godot;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Models.Animations;

public static class SceneObjectBaker
{
    private const int TexelsPerBind = 3;

    private const int ChannelsPerTexel = 4;

    private const int CountRow = 0;

    private const int FirstFrameRow = 1;

    private const int BonesPerVertex = 4;

    private const string DummyPattern = "dummy_*";

    public static BakedLoop? Bake(Node3D root, string contentPath,
        IReadOnlyDictionary<ArrayMesh, ImporterMesh> meshSources)
    {
        if (BakeLoop(root, contentPath, meshSources) is not { } loop)
        {
            return null;
        }

        foreach (var mesh in loop.Meshes)
        {
            for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
            {
                SetLoopedShader(mesh.Mesh.SurfaceGetMaterial(surface), loop.Frames, mesh, contentPath);
            }
        }

        return loop;
    }

    public static BakedLoop? BakeLoop(Node3D root, string contentPath,
        IReadOnlyDictionary<ArrayMesh, ImporterMesh>? meshSources = null)
    {
        var started = Stopwatch.GetTimestamp();
        var players = FindPlayers(root, TopAnimationExtension.AnimationPlayerName);
        var animations = players.Select(ReadAutoplay).OfType<Animation>().ToList();

        if (animations.Count == 0)
        {
            return null;
        }

        var tree = new JointTree(root);
        var clips = animations.Select(animation => ReadClip(animation, root, tree)).ToList();
        var clipOf = AssignClips(tree.Joints, clips, contentPath);
        var meshes = new List<MeshInstance3D>();
        var binds = FindBinds(root, tree, clipOf, meshes, contentPath, meshSources);

        if (binds.Count == 0)
        {
            return null;
        }

        var frameCounts = binds.Select(bind => bind.Clip < 0 ? 1 : clips[bind.Clip].FrameCount).ToArray();
        var width = binds.Count * TexelsPerBind;
        var height = FirstFrameRow + frameCounts.Max() + 1;
        var texels = new Half[width * height * ChannelsPerTexel];
        var bounds = new Aabb?[meshes.Count];
        var pose = new Pose(tree.Joints);

        for (var bind = 0; bind < binds.Count; bind++)
        {
            texels[(CountRow * width + bind * TexelsPerBind) * ChannelsPerTexel] = (Half)frameCounts[bind];
        }

        WriteRow(texels, width, FirstFrameRow, pose.Sample(null, 0.0), binds, -1, bounds);

        for (var clip = 0; clip < clips.Count; clip++)
        {
            var length = clips[clip].Animation.Length;
            var frameCount = clips[clip].FrameCount;

            for (var frame = 0; frame < frameCount; frame++)
            {
                var time = frameCount > 1 ? length * frame / (frameCount - 1) : 0.0;

                WriteRow(texels, width, FirstFrameRow + frame, pose.Sample(clips[clip], time), binds, clip, bounds);
            }
        }

        for (var bind = 0; bind < binds.Count; bind++)
        {
            CloseLoop(texels, width, bind, frameCounts[bind], binds[bind].SkeletonJoint >= 0);
        }

        var image = Image.CreateFromData(width, height, false, Image.Format.Rgbah,
            MemoryMarshal.AsBytes(texels.AsSpan()));
        var texture = ImageTexture.CreateFromImage(image);
        var materialTargets = ReadMaterialTargets(root);
        var bakedSources = new Dictionary<ArrayMesh, ImporterMesh>();

        for (var index = 0; index < meshes.Count; index++)
        {
            var firstBind = binds.FindIndex(bind => bind.Mesh == index);
            var source = ShowBaked(root, meshes[index], firstBind, binds[firstBind].SkeletonJoint >= 0,
                bounds[index] ?? meshes[index].Mesh.GetAabb(), meshSources);

            bakedSources[source.GetMesh()] = source;
        }

        foreach (var target in materialTargets)
        {
            target.Animation.TrackSetPath(target.Track, $"{root.GetPathTo(target.Node)}:{target.Property}");
        }

        foreach (var player in players)
        {
            Free(player);
        }

        foreach (var node in root.FindChildren("*", nameof(Skeleton3D), owned: false))
        {
            Free(node);
        }

        foreach (var node in root.FindChildren(DummyPattern, owned: false))
        {
            if (Naming.TryParseDummy(node.Name, out _))
            {
                Free(node);
            }
        }

        Log.Info($"baked {clips.Count} clips of {contentPath} for {binds.Count} binds: {width}x{height} texels, " +
                 $"{texels.Length * sizeof(ushort)} bytes, {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0.0} ms");

        return new BakedLoop(texture, image, frameCounts.Max() / AnimationRate.FramesPerSecond, meshes, bakedSources);
    }

    private static List<AnimationPlayer> FindPlayers(Node root, string namePrefix)
    {
        return root.GetChildren().OfType<AnimationPlayer>()
            .Where(player => player.Name.ToString().StartsWith(namePrefix))
            .ToList();
    }

    private static Animation? ReadAutoplay(AnimationPlayer player)
    {
        return string.IsNullOrEmpty(player.Autoplay) || !player.HasAnimation(player.Autoplay)
            ? null
            : player.GetAnimation(player.Autoplay);
    }

    private static Clip ReadClip(Animation animation, Node root, JointTree tree)
    {
        var tracks = new List<Track>();

        for (var track = 0; track < animation.GetTrackCount(); track++)
        {
            var type = animation.TrackGetType(track);

            if (type is not (Animation.TrackType.Position3D or Animation.TrackType.Rotation3D
                    or Animation.TrackType.Scale3D)
                || !animation.TrackIsEnabled(track))
            {
                continue;
            }

            var path = animation.TrackGetPath(track);
            var node = root.GetNodeOrNull(new NodePath(path.GetConcatenatedNames()));
            var joint = node is Skeleton3D skeleton && path.GetSubNameCount() > 0
                ? tree.FindBone(skeleton, skeleton.FindBone(path.GetSubName(0)))
                : tree.Find(node);

            if (joint >= 0)
            {
                tracks.Add(new Track(track, type, joint));
            }
        }

        return new Clip(animation, tracks, RigBaker.CountFrames((float)animation.Length));
    }

    private static int[] AssignClips(IReadOnlyList<Joint> joints, List<Clip> clips, string contentPath)
    {
        var clipOf = new int[joints.Count];

        Array.Fill(clipOf, -1);

        for (var clip = 0; clip < clips.Count; clip++)
        {
            foreach (var track in clips[clip].Tracks)
            {
                clipOf[track.Joint] = clip;
            }
        }

        for (var joint = 0; joint < joints.Count; joint++)
        {
            var parent = joints[joint].Parent;

            if (parent < 0 || clipOf[parent] < 0 || clipOf[parent] == clipOf[joint])
            {
                continue;
            }

            if (clipOf[joint] >= 0)
            {
                Log.Warning($"{contentPath}: a joint moves with clips {clipOf[parent]} and {clipOf[joint]}, " +
                            $"the bake keeps clip {clipOf[joint]} only");

                continue;
            }

            clipOf[joint] = clipOf[parent];
        }

        return clipOf;
    }

    private static List<Bind> FindBinds(Node root, JointTree tree, int[] clipOf, List<MeshInstance3D> meshes,
        string contentPath, IReadOnlyDictionary<ArrayMesh, ImporterMesh>? meshSources)
    {
        var binds = new List<Bind>();

        foreach (var mesh in root.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>())
        {
            var meshJoint = tree.Find(mesh);

            if (mesh.Mesh is not ArrayMesh arrays)
            {
                continue;
            }

            if (mesh.Skin is { } skin && mesh.GetNodeOrNull<Skeleton3D>(mesh.Skeleton) is { } skeleton)
            {
                var boxes = MeasureBindBoxes(arrays, skin.GetBindCount(), meshSources);

                for (var bind = 0; bind < skin.GetBindCount(); bind++)
                {
                    var name = skin.GetBindName(bind).ToString();
                    var bone = string.IsNullOrEmpty(name) ? skin.GetBindBone(bind) : skeleton.FindBone(name);
                    var joint = tree.FindBone(skeleton, bone);

                    if (joint < 0)
                    {
                        Log.Warning($"{contentPath}: the bind {bind} ({name}) of {mesh.Name} has no bone and stays " +
                                    "in its bind pose");

                        joint = tree.Find(skeleton);
                    }

                    binds.Add(new Bind(meshJoint, tree.Find(skeleton), joint, skin.GetBindPose(bind),
                        clipOf[joint] >= 0 ? clipOf[joint] : clipOf[meshJoint], meshes.Count, boxes[bind]));
                }
            }
            else if (clipOf[meshJoint] >= 0)
            {
                binds.Add(new Bind(meshJoint, -1, meshJoint, Transform3D.Identity, clipOf[meshJoint], meshes.Count,
                    arrays.GetAabb()));
            }
            else
            {
                continue;
            }

            meshes.Add(mesh);
        }

        return binds;
    }

    private static Aabb?[] MeasureBindBoxes(ArrayMesh mesh, int bindCount,
        IReadOnlyDictionary<ArrayMesh, ImporterMesh>? meshSources)
    {
        var boxes = new Aabb?[bindCount];

        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            using var arrays = ReadSurfaceArrays(mesh, surface, meshSources);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();

            for (var index = 0; index < bones.Length; index++)
            {
                var bind = bones[index];

                if (weights[index] > 0f && bind < bindCount)
                {
                    var vertex = vertices[index / BonesPerVertex];

                    boxes[bind] = boxes[bind]?.Expand(vertex) ?? new Aabb(vertex, Vector3.Zero);
                }
            }
        }

        return boxes;
    }

    private static void WriteRow(Half[] texels, int width, int row, Transform3D[] globals, List<Bind> binds, int clip,
        Aabb?[] bounds)
    {
        for (var index = 0; index < binds.Count; index++)
        {
            var bind = binds[index];

            if (bind.Clip != clip)
            {
                continue;
            }

            var matrix = bind.SkeletonJoint < 0
                ? globals[bind.Joint]
                : globals[bind.MeshJoint] * globals[bind.SkeletonJoint].AffineInverse() * globals[bind.Joint] *
                  bind.Pose;

            RigBaker.Write(texels, (row * width + index * TexelsPerBind) * ChannelsPerTexel, matrix);

            if (bind.Box is { } box)
            {
                bounds[bind.Mesh] = bounds[bind.Mesh]?.Merge(matrix * box) ?? matrix * box;
            }
        }
    }

    private static void CloseLoop(Half[] texels, int width, int bind, int frameCount, bool isSkinned)
    {
        var lastRow = FirstFrameRow + frameCount - 1;
        var sourceRow = isSkinned ? FirstFrameRow : lastRow;

        Array.Copy(texels, (sourceRow * width + bind * TexelsPerBind) * ChannelsPerTexel, texels,
            ((lastRow + 1) * width + bind * TexelsPerBind) * ChannelsPerTexel, TexelsPerBind * ChannelsPerTexel);
    }

    private static ImporterMesh ShowBaked(Node3D root, MeshInstance3D mesh, int firstBind, bool isSkinned,
        Aabb bounds, IReadOnlyDictionary<ArrayMesh, ImporterMesh>? meshSources)
    {
        var source = (ArrayMesh)mesh.Mesh;
        var rebuilt = new ImporterMesh { ResourceName = source.ResourceName };

        for (var surface = 0; surface < source.GetSurfaceCount(); surface++)
        {
            // Without using, the garbage collector can free the arrays while AddSurface still reads them in the engine.
            using var arrays = ReadSurfaceArrays(source, surface, meshSources);
            var vertexCount = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
            var bones = isSkinned ? arrays[(int)Mesh.ArrayType.Bones].AsInt32Array() : new int[vertexCount * BonesPerVertex];
            var weights = isSkinned
                ? arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array()
                : new float[vertexCount * BonesPerVertex];

            for (var index = 0; index < bones.Length; index++)
            {
                bones[index] = isSkinned ? bones[index] + firstBind : firstBind;
                weights[index] = isSkinned ? weights[index] : index % BonesPerVertex == 0 ? 1f : 0f;
            }

            arrays[(int)Mesh.ArrayType.Bones] = bones;
            arrays[(int)Mesh.ArrayType.Weights] = weights;

            rebuilt.AddSurface(source.SurfaceGetPrimitiveType(surface), arrays,
                material: source.SurfaceGetMaterial(surface), name: source.SurfaceGetName(surface));
        }

        if (mesh.GetParent() != root)
        {
            mesh.Owner = null;
            mesh.GetParent().RemoveChild(mesh);
            root.AddChild(mesh);
            mesh.Owner = root;
        }

        mesh.Mesh = rebuilt.GetMesh();
        mesh.Skin = null;
        mesh.Skeleton = new NodePath();
        mesh.Transform = Transform3D.Identity;
        mesh.CustomAabb = bounds;

        return rebuilt;
    }

    private static Godot.Collections.Array ReadSurfaceArrays(ArrayMesh mesh, int surface,
        IReadOnlyDictionary<ArrayMesh, ImporterMesh>? meshSources)
    {
        if (meshSources?.GetValueOrDefault(mesh) is not { } source
            || source.GetSurfaceCount() != mesh.GetSurfaceCount())
        {
            return mesh.SurfaceGetArrays(surface);
        }

        using var arrays = source.GetSurfaceArrays(surface);

        return arrays.Duplicate();
    }

    private static void SetLoopedShader(Material? material, Texture2D frames, Node mesh, string contentPath)
    {
        if (material is ShaderMaterial shaded
            && ModelShaderBuilder.ResolveShader(shaded.Shader, Skinning.Looped) is { } looped)
        {
            shaded.Shader = looped;
            shaded.SetShaderParameter(ModelShaderBuilder.BoneFrames, frames);
        }
        else
        {
            Log.Warning($"{contentPath}: a surface of {mesh.Name} has no model shader and shows in its bind pose");
        }
    }

    private static List<MaterialTarget> ReadMaterialTargets(Node root)
    {
        var targets = new List<MaterialTarget>();

        foreach (var player in FindPlayers(root, MaterialTracks.PlayerName))
        {
            foreach (var name in player.GetAnimationList())
            {
                var animation = player.GetAnimation(name);

                for (var track = 0; track < animation.GetTrackCount(); track++)
                {
                    var path = animation.TrackGetPath(track);

                    if (root.GetNodeOrNull(new NodePath(path.GetConcatenatedNames())) is { } node)
                    {
                        targets.Add(new MaterialTarget(animation, track, node, path.GetConcatenatedSubNames()));
                    }
                }
            }
        }

        return targets;
    }

    private static void Free(Node node)
    {
        if (!GodotObject.IsInstanceValid(node))
        {
            return;
        }

        node.GetParent().RemoveChild(node);
        node.Free();
    }

    private record Joint(int Parent, Transform3D Rest, Vector3 Position, Quaternion Rotation, Vector3 Scale);

    private record BoneKey(Skeleton3D Skeleton, int Bone);

    private record Track(int Index, Animation.TrackType Type, int Joint);

    private record Clip(Animation Animation, List<Track> Tracks, int FrameCount);

    private record Bind(int MeshJoint, int SkeletonJoint, int Joint, Transform3D Pose, int Clip, int Mesh, Aabb? Box);

    private record MaterialTarget(Animation Animation, int Track, Node Node, string Property);

    private class JointTree
    {
        private readonly Dictionary<Node, int> _nodes = new Dictionary<Node, int>();

        private readonly Dictionary<BoneKey, int> _bones = new Dictionary<BoneKey, int>();

        public JointTree(Node root)
        {
            AddChildren(root, -1);
        }

        public List<Joint> Joints { get; } = [];

        public int Find(Node? node)
        {
            return node != null && _nodes.TryGetValue(node, out var joint) ? joint : -1;
        }

        public int FindBone(Skeleton3D skeleton, int bone)
        {
            return _bones.TryGetValue(new BoneKey(skeleton, bone), out var joint) ? joint : -1;
        }

        private void AddChildren(Node node, int parent)
        {
            foreach (var child in node.GetChildren())
            {
                if (child is not Node3D placed)
                {
                    continue;
                }

                var joint = Add(new Joint(parent, placed.Transform, placed.Position, placed.Quaternion, placed.Scale));

                _nodes[placed] = joint;

                if (placed is Skeleton3D skeleton)
                {
                    foreach (var bone in skeleton.GetParentlessBones())
                    {
                        AddBone(skeleton, bone, joint);
                    }
                }

                AddChildren(placed, joint);
            }
        }

        private void AddBone(Skeleton3D skeleton, int bone, int parent)
        {
            var joint = Add(new Joint(parent, skeleton.GetBonePose(bone), skeleton.GetBonePosePosition(bone),
                skeleton.GetBonePoseRotation(bone), skeleton.GetBonePoseScale(bone)));

            _bones[new BoneKey(skeleton, bone)] = joint;

            foreach (var child in skeleton.GetBoneChildren(bone))
            {
                AddBone(skeleton, child, joint);
            }
        }

        private int Add(Joint joint)
        {
            Joints.Add(joint);

            return Joints.Count - 1;
        }
    }

    private class Pose(IReadOnlyList<Joint> joints)
    {
        private readonly Vector3[] _positions = new Vector3[joints.Count];

        private readonly Quaternion[] _rotations = new Quaternion[joints.Count];

        private readonly Vector3[] _scales = new Vector3[joints.Count];

        private readonly bool[] _isMoved = new bool[joints.Count];

        private readonly Transform3D[] _globals = new Transform3D[joints.Count];

        public Transform3D[] Sample(Clip? clip, double time)
        {
            Array.Clear(_isMoved);

            foreach (var track in clip?.Tracks ?? [])
            {
                var joint = track.Joint;

                if (!_isMoved[joint])
                {
                    _positions[joint] = joints[joint].Position;
                    _rotations[joint] = joints[joint].Rotation;
                    _scales[joint] = joints[joint].Scale;
                    _isMoved[joint] = true;
                }

                switch (track.Type)
                {
                    case Animation.TrackType.Position3D:
                        _positions[joint] = clip!.Animation.PositionTrackInterpolate(track.Index, time);

                        break;
                    case Animation.TrackType.Rotation3D:
                        _rotations[joint] = clip!.Animation.RotationTrackInterpolate(track.Index, time);

                        break;
                    case Animation.TrackType.Scale3D:
                        _scales[joint] = clip!.Animation.ScaleTrackInterpolate(track.Index, time);

                        break;
                }
            }

            for (var joint = 0; joint < joints.Count; joint++)
            {
                var local = _isMoved[joint]
                    ? new Transform3D(new Basis(_rotations[joint]) * Basis.FromScale(_scales[joint]), _positions[joint])
                    : joints[joint].Rest;
                var parent = joints[joint].Parent;

                _globals[joint] = parent < 0 ? local : _globals[parent] * local;
            }

            return _globals;
        }
    }
}
