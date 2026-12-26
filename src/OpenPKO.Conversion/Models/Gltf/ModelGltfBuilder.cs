using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Conversion.Models.Characters;
using OpenPKO.Conversion.Gltf;
using OpenPKO.Logging;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Animation;
using OpenPKO.Legacy.MindPower.Geometry;
using OpenPKO.Legacy.Tables.Custom;

namespace OpenPKO.Conversion.Models.Gltf
{
    /// <summary>
    /// Builds the glTF document for one model. It wraps <see cref="GltfBuilder"/>
    /// with the vocabulary of the original client's model formats and holds the
    /// state that spans a whole model.
    /// </summary>
    public class ModelGltfBuilder
    {
        private const string Generator = "OpenPKO.Conversion";

        private static readonly Helper[] NoHelpers = Array.Empty<Helper>();

        private readonly GltfBuilder _gltf;
        private readonly string _name;
        private readonly MeshWriter _meshes;
        private readonly SkeletonWriter _skeletons;
        private readonly List<SkinnedObject> _skinnedObjects = new List<SkinnedObject>();
        private readonly HashSet<GeometryObject> _skinnedGeometry = new HashSet<GeometryObject>();

        private GltfSkinRef _skin;
        private int _helperIndex;

        public ModelGltfBuilder(string name, string textureUriPrefix = null, int? litSubset = null,
            Func<TextureStage, float, bool> isTextureTranslucent = null, bool isUnlit = false)
        {
            _gltf = new GltfBuilder(name, Generator);
            _name = name;
            _meshes = new MeshWriter(_gltf,
                new MaterialWriter(_gltf, name, textureUriPrefix, isTextureTranslucent, isUnlit), litSubset);
            _skeletons = new SkeletonWriter(_gltf);
        }

        public GltfFile Build()
        {
            return _gltf.Build();
        }

        public void AddRigged(BoneAnimation skeleton, GeometryObject[] parts, CharacterAction[] actions,
            bool emitClips)
        {
            var boneNodes = _skeletons.AddSkeleton(skeleton);

            _skeletons.AddDummies(skeleton, boneNodes);

            foreach (var part in parts)
            {
                AddPart(part, skeleton, boneNodes).AsRoot();
            }

            if (emitClips)
            {
                _skeletons.AddClips(skeleton, boneNodes, actions);
            }
        }

        public void AddRig(BoneAnimation skeleton)
        {
            var boneNodes = _skeletons.AddSkeleton(skeleton);

            _skeletons.AddDummies(skeleton, boneNodes);
            _skeletons.AddSkin(skeleton, boneNodes, _name);
        }

        public void AddClip(BoneAnimation skeleton, Matrix4x4[][] keys, int startFrame, int endFrame)
        {
            var boneNodes = _skeletons.AddSkeleton(skeleton);

            _skeletons.AddSkin(skeleton, boneNodes, _name);
            _skeletons.AddBoneAnimation(skeleton, boneNodes, keys, startFrame, endFrame, _name);
        }

        public void AddRiggedObject(GeometryObject obj, BoneAnimation skeleton)
        {
            var boneNodes = _skeletons.AddSkeleton(skeleton);

            AddPart(obj, skeleton, boneNodes).AsRoot();
            AddHelpers(HelpersOf(obj));
        }

        public void AddObject(GeometryObject obj)
        {
            AddObjects(new[] { obj }, HelpersOf(obj));
        }

        public void AddRigidPart(GeometryObject part, IReadOnlyList<ClipRange> clips)
        {
            var node = AddGeometry(new[] { part })[0].AsRoot();

            AddHelpers(HelpersOf(part));

            if (DecomposeMatrixFrames(part) is not { } track)
            {
                return;
            }

            if (clips.Count == 0)
            {
                AddMatrixAnimation(track, node, 0, track.Length - 1, node.Name);

                return;
            }

            foreach (var clip in clips)
            {
                AddMatrixAnimation(track, node, clip.StartFrame, clip.EndFrame, clip.Name);
            }
        }

        public void AddSceneModel(SceneModel model)
        {
            var nodes = AddObjects(model.GeometryObjects, model.Helpers);

            for (var i = 0; i < nodes.Length; i++)
            {
                if (!_skinnedGeometry.Contains(model.GeometryObjects[i]))
                {
                    AddBoundingBoxes(model.GeometryObjects[i], nodes[i]);
                }
            }
        }

        private GltfNodeRef[] AddObjects(GeometryObject[] objects, Helper[] helpers)
        {
            var nodes = AddGeometry(objects);

            Parent(objects, nodes);
            AddHelpers(helpers);

            for (var i = 0; i < objects.Length; i++)
            {
                if (!_skinnedGeometry.Contains(objects[i]))
                {
                    AddMatrixAnimation(objects[i], nodes[i]);
                }
            }

            foreach (var entry in _skinnedObjects)
            {
                _skeletons.AddBoneAnimation(entry.Skeleton, entry.BoneNodes,
                    BoneTracks.Convert(entry.Skeleton), 0, entry.Skeleton.FrameCount - 1,
                    Naming.Geometry(entry.Object.Id));
            }

            return nodes;
        }

        public void AddSceneTree(SceneTree tree)
        {
            var nodes = new Dictionary<uint, SceneNode>();

            foreach (var node in tree.Nodes)
            {
                nodes[node.Handle] = node;
            }

            var placed = new Dictionary<uint, GltfNodeRef>();
            var children = new List<PlacedChild>();

            foreach (var node in tree.Nodes)
            {
                switch (node.Data)
                {
                    case SceneDummy dummy when node.ParentHandle != SceneNode.NoHandle:
                        placed[node.Handle] = AddSceneDummy(dummy);
                        children.Add(new PlacedChild(node.ParentHandle, placed[node.Handle]));

                        break;
                    case BoneAnimation skeleton:
                        AddSceneSkeleton(node, skeleton, tree.Nodes, children);

                        break;
                    case GeometryObject geometry when !IsUnderSkeleton(node, nodes):
                        placed[node.Handle] = AddSceneObject(geometry);
                        children.Add(new PlacedChild(node.ParentHandle, placed[node.Handle]));

                        break;
                    case Helper:
                        Log.Warning($"helper node {node.Id} of the scene tree is skipped");

                        break;
                }
            }

            foreach (var child in children)
            {
                if (placed.TryGetValue(child.ParentHandle, out var parent))
                {
                    parent.AddChild(child.Node);
                }
                else
                {
                    child.Node.AsRoot();
                }
            }
        }

        private static bool IsUnderSkeleton(SceneNode node, Dictionary<uint, SceneNode> nodes)
        {
            return nodes.TryGetValue(node.ParentHandle, out var parent) && parent.Data is BoneAnimation;
        }

        private GltfNodeRef AddSceneDummy(SceneDummy dummy)
        {
            var name = Naming.Dummy(dummy.Id);
            var node = _gltf.AddNode(name);
            var track = dummy.Animation is { Frames.Length: > 0 } animation
                ? DecomposeMatrixFrames(animation.Frames, $"dummy {dummy.Id}")
                : null;

            if (track != null && Matrix4x4.Decompose(Axis.ToGltf(dummy.Local),
                    out var scale, out var rotation, out var translation))
            {
                node.WithTrs(translation, rotation, scale);
            }
            else
            {
                Axis.Place(node, dummy.Local);
            }

            if (track != null)
            {
                AddMatrixAnimation(track, node, 0, track.Length - 1, name);
            }

            return node;
        }

        private GltfNodeRef AddSceneObject(GeometryObject geometry)
        {
            var name = Naming.Geometry(geometry.Id);
            var meshes = _meshes.Add(geometry, name);
            var node = _gltf.AddNode(name).WithMesh(meshes.Mesh);

            PlaceNode(geometry, node, skinned: false);

            if (meshes.LitMesh != null)
            {
                node.AddChild(_gltf.AddNode(Naming.LitShell(name)).WithMesh(meshes.LitMesh));
            }

            AddMatrixAnimation(geometry, node);
            AddHelpers(HelpersOf(geometry));

            return node;
        }

        private void AddSceneSkeleton(SceneNode controller, BoneAnimation skeleton, SceneNode[] treeNodes,
            List<PlacedChild> children)
        {
            var parts = treeNodes
                .Where(node => node.ParentHandle == controller.Handle && node.Data is GeometryObject)
                .Select(node => (GeometryObject)node.Data)
                .ToList();

            if (parts.Count == 0)
            {
                Log.Warning($"bone controller {controller.Id} of the scene tree has no primitive, skipped");

                return;
            }

            var name = Naming.Geometry(parts[0].Id);
            var container = _gltf.AddNode(Naming.SkeletonContainer(name));
            var boneNodes = _skeletons.AddSkeleton(skeleton, container);
            var skin = _skeletons.AddSkin(skeleton, boneNodes, name);

            _skeletons.AddDummies(skeleton, boneNodes);
            children.Add(new PlacedChild(controller.ParentHandle, container));

            foreach (var part in parts)
            {
                var partName = Naming.Geometry(part.Id);
                var attributes = HasBlendData(part.Mesh) ? _meshes.AddSkinAttributes(part.Mesh) : null;
                var node = _gltf.AddNode(partName).WithMesh(_meshes.Add(part, partName, attributes).Mesh);

                if (attributes != null)
                {
                    node.WithSkin(skin);
                }
                else
                {
                    Log.Warning($"part {part.Id} of bone controller {controller.Id} carries no blend data, " +
                                "mesh stays rigid");
                    Axis.Place(node, part.LocalMatrix);
                }

                children.Add(new PlacedChild(controller.ParentHandle, node));
                AddHelpers(HelpersOf(part));
            }

            _skeletons.AddBoneAnimation(skeleton, boneNodes, BoneTracks.Convert(skeleton), 0,
                skeleton.FrameCount - 1, name);
        }

        private static Helper[] HelpersOf(GeometryObject obj)
        {
            return obj.Helper == null ? NoHelpers : new[] { obj.Helper };
        }

        private static bool HasBlendData(Mesh mesh)
        {
            return mesh.SkinBlends != null && mesh.SkinBlends.Length > 0
                                           && mesh.BoneIndices != null && mesh.BoneIndices.Length > 0;
        }

        private static Matrix4x4[] MatrixFrames(GeometryObject obj)
        {
            var frames = obj.Animation?.Matrix?.Frames;

            return frames != null && frames.Length > 0 ? frames : null;
        }

        private static void WarnAboutIgnoredData(GeometryObject obj, BoneAnimation skeleton, bool hasBlends)
        {
            if (skeleton == null && obj.Mesh.SkinBlends != null && obj.Mesh.SkinBlends.Length > 0)
            {
                Log.Warning($"skinning data on object {obj.Id} ignored");
            }

            if (skeleton != null && !hasBlends)
            {
                Log.Warning($"bone animation on object {obj.Id} ignored, no blend data");
            }

            if (obj.Mesh.PointType != 4)
            {
                Log.Warning($"object {obj.Id} uses primitive type {obj.Mesh.PointType}, " +
                            "only triangle lists convert");
            }
        }

        private GltfNodeRef[] AddGeometry(GeometryObject[] objects)
        {
            var nodes = new GltfNodeRef[objects.Length];
            var ids = new HashSet<uint>();

            for (var i = 0; i < objects.Length; i++)
            {
                var obj = objects[i];
                var skeleton = obj.Animation?.Bone;
                var hasBlends = HasBlendData(obj.Mesh);
                var skinned = skeleton != null && hasBlends;

                WarnAboutIgnoredData(obj, skeleton, hasBlends);

                var attributes = skinned ? _meshes.AddSkinAttributes(obj.Mesh) : null;
                var nodeName = Naming.Geometry(obj.Id);
                var meshes = _meshes.Add(obj, nodeName, attributes);
                var node = _gltf.AddNode(nodeName).WithMesh(meshes.Mesh);

                PlaceNode(obj, node, skinned);

                if (!ids.Add(obj.Id))
                {
                    Log.Warning($"object id {obj.Id} occurs more than once, nodes share the name '{nodeName}'");
                }

                nodes[i] = node;

                if (meshes.LitMesh != null)
                {
                    node.AddChild(_gltf.AddNode(Naming.LitShell(nodeName)).WithMesh(meshes.LitMesh));
                }

                if (skinned)
                {
                    AddOwnSkeleton(obj, skeleton, node, nodeName);
                }
            }

            return nodes;
        }

        private void AddBoundingBoxes(GeometryObject obj, GltfNodeRef node)
        {
            foreach (var box in obj.Helper?.BoundingBoxes ?? Array.Empty<BoundingBox>())
            {
                var boxNode = _gltf.AddNode(Naming.BoundingBox(box.Id));

                Axis.Place(boxNode, BoxPlacement(box, obj.LocalMatrix));
                node.AddChild(boxNode);
            }
        }

        private static Matrix4x4 BoxPlacement(BoundingBox box, Matrix4x4 geometryMatrix)
        {
            var world = box.Matrix * geometryMatrix;
            var engineScale = new Vector3(
                new Vector3(world.M11, world.M12, world.M13).Length(),
                new Vector3(world.M21, world.M22, world.M23).Length(),
                new Vector3(world.M31, world.M32, world.M33).Length());
            var size = Vector3.Abs(box.BoxExtents) * engineScale * 2f;

            return Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(box.BoxCenter) * box.Matrix;
        }

        private void AddHelpers(Helper[] helpers)
        {
            foreach (var helper in helpers)
            {
                foreach (var dummy in helper.Dummies ?? Array.Empty<HelperDummy>())
                {
                    var dummyNode = _gltf.AddNode(Naming.Dummy(dummy.Id));

                    Axis.Place(dummyNode, dummy.Matrix);

                    dummyNode.AsRoot();
                }

                foreach (var helperMesh in helper.Meshes ?? Array.Empty<HelperMesh>())
                {
                    var nodeName = Naming.Helper(helperMesh.Name, _helperIndex++);
                    var node = _gltf.AddNode(nodeName).WithMesh(_meshes.AddHelper(helperMesh, nodeName));

                    Axis.Place(node, helperMesh.Matrix);

                    node.AsRoot();
                }
            }
        }

        private static MatrixTrack DecomposeMatrixFrames(GeometryObject obj)
        {
            var frames = MatrixFrames(obj);

            return frames == null ? null : DecomposeMatrixFrames(frames, $"object {obj.Id}");
        }

        private static MatrixTrack DecomposeMatrixFrames(Matrix4x4[] frames, string owner)
        {
            var track = new MatrixTrack(frames.Length);
            var previous = Quaternion.Identity;

            for (var i = 0; i < frames.Length; i++)
            {
                if (!Matrix4x4.Decompose(Axis.ToGltf(frames[i]),
                        out var scale, out var rotation, out var translation))
                {
                    Log.Warning($"matrix animation on {owner} is not TRS-decomposable, skipped");

                    return null;
                }

                if (i > 0 && Quaternion.Dot(previous, rotation) < 0)
                {
                    rotation = new Quaternion(-rotation.X, -rotation.Y, -rotation.Z, -rotation.W);
                }

                previous = rotation;
                track.Translations[i] = translation;
                track.Rotations[i] = new Vector4(rotation.X, rotation.Y, rotation.Z, rotation.W);
                track.Scales[i] = scale;
            }

            return track;
        }

        private void AddMatrixAnimation(GeometryObject obj, GltfNodeRef node)
        {
            if (DecomposeMatrixFrames(obj) is { } track)
            {
                AddMatrixAnimation(track, node, 0, track.Length - 1, node.Name);
            }
        }

        private void AddMatrixAnimation(MatrixTrack track, GltfNodeRef node, int startFrame, int endFrame,
            string name)
        {
            var start = Math.Max(startFrame, 0);
            var end = Math.Min(endFrame, track.Length - 1);

            if (start != startFrame || end != endFrame)
            {
                Log.Warning($"clip {name} range {startFrame}..{endFrame} clamped to 0..{track.Length - 1}");
            }

            if (end < start)
            {
                Log.Warning($"clip {name} has an empty range, skipped");

                return;
            }

            var input = _gltf.Buffer.AddScalars(Timeline.Seconds(end - start + 1), withMinMax: true);

            _gltf
                .AddAnimation(name)
                .AddChannel(input, _gltf.Buffer.AddVec3(track.Translations[start..(end + 1)], withMinMax: false,
                    vertexData: false), node, "translation")
                .AddChannel(input, _gltf.Buffer.AddVec4(track.Rotations[start..(end + 1)]), node, "rotation")
                .AddChannel(input, _gltf.Buffer.AddVec3(track.Scales[start..(end + 1)], withMinMax: false,
                    vertexData: false), node, "scale");
        }

        private GltfNodeRef AddPart(GeometryObject part, BoneAnimation skeleton, GltfNodeRef[] boneNodes)
        {
            var skinned = HasBlendData(part.Mesh);
            SkinAttributes attributes = null;

            if (skinned)
            {
                attributes = _meshes.AddSkinAttributes(part.Mesh);
            }
            else
            {
                Log.Warning($"part {part.Id} carries no blend data, mesh stays rigid");
            }

            var nodeName = Naming.Geometry(part.Id);
            var node = _gltf.AddNode(nodeName).WithMesh(_meshes.Add(part, nodeName, attributes).Mesh);

            if (skinned)
            {
                _skin ??= _skeletons.AddSkin(skeleton, boneNodes, _name);
                node.WithSkin(_skin);
            }
            else
            {
                Axis.Place(node, part.LocalMatrix);
            }

            return node;
        }

        private void AddOwnSkeleton(GeometryObject obj, BoneAnimation skeleton, GltfNodeRef node, string nodeName)
        {
            var container = _gltf.AddNode(Naming.SkeletonContainer(nodeName)).AsRoot();
            var boneNodes = _skeletons.AddSkeleton(skeleton, container);

            _skeletons.AddDummies(skeleton, boneNodes);

            node.WithSkin(_skeletons.AddSkin(skeleton, boneNodes, nodeName));
            _skinnedObjects.Add(new SkinnedObject { Object = obj, Skeleton = skeleton, BoneNodes = boneNodes });
            _skinnedGeometry.Add(obj);
        }

        private void PlaceNode(GeometryObject obj, GltfNodeRef node, bool skinned)
        {
            var animated = MatrixFrames(obj) != null;

            if (skinned)
            {
                if (!obj.LocalMatrix.IsIdentity)
                {
                    Log.Warning($"object {obj.Id} is skinned, its local matrix is ignored");
                }

                if (animated)
                {
                    Log.Warning($"object {obj.Id} has both bone and matrix animation, " +
                                "the matrix animation is ignored");
                }

                return;
            }

            if (animated && Matrix4x4.Decompose(Axis.ToGltf(obj.LocalMatrix),
                    out var scale, out var rotation, out var translation))
            {
                node.WithTrs(translation, rotation, scale);
            }
            else
            {
                Axis.Place(node, obj.LocalMatrix);
            }
        }

        private void Parent(GeometryObject[] objects, GltfNodeRef[] nodes)
        {
            for (var i = 0; i < objects.Length; i++)
            {
                var parentIndex = objects[i].ParentId;

                if (parentIndex != uint.MaxValue && parentIndex < objects.Length && parentIndex != i)
                {
                    if (_skinnedGeometry.Contains(objects[i]))
                    {
                        Log.Warning($"object {objects[i].Id} is skinned, its parent link is ignored");
                    }

                    nodes[parentIndex].AddChild(nodes[i]);
                }
                else
                {
                    if (parentIndex != uint.MaxValue)
                    {
                        Log.Warning($"object {objects[i].Id} has no resolvable parent " +
                                    $"at index {parentIndex}, kept as a root");
                    }

                    nodes[i].AsRoot();
                }
            }
        }

        private class MatrixTrack
        {
            public MatrixTrack(int length)
            {
                Translations = new Vector3[length];
                Rotations = new Vector4[length];
                Scales = new Vector3[length];
            }

            public int Length => Translations.Length;

            public Vector3[] Translations { get; }

            public Vector4[] Rotations { get; }

            public Vector3[] Scales { get; }
        }

        private record PlacedChild(uint ParentHandle, GltfNodeRef Node);

        private class SkinnedObject
        {
            public GeometryObject Object;
            public BoneAnimation Skeleton;
            public GltfNodeRef[] BoneNodes;
        }
    }
}
