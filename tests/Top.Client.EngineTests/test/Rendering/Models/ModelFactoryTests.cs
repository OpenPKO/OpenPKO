using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CancellationTokenSource = System.Threading.CancellationTokenSource;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.EngineTests.Test.Features.Characters;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Models.Gltf;
using Top.Contracts.Tables.Characters.Bodies;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Rendering.Models;

[TestSuite]
[RequireGodotRuntime]
public class ModelFactoryTests
{
    private const string BaseMap = "base_map";

    private const string FlipbookModel = "models/scene/cc-bd044.glb";

    private const string LandingSignModel = "models/character/0268.glb";

    private const string UvOffset = "uv_offset";

    private const string UvOffsetNext = "uv_offset_next";

    private const string UvBlend = "uv_blend";

    private const double LegacyFrameSeconds = 1.0 / 30.0;

    private const int LanceTypeId = 1;

    private const string BoneFrames = "bone_frames";

    private const string MaterialPlayerPattern = "MaterialAnimationPlayer*";

    private const string NodeAnimatedModel = "models/scene/bl-bd013.glb";

    private const string TwoSkinModel = "models/scene/nml-bd083.glb";

    private const string ClipLengthsModel = "models/scene/cc-bd007.glb";

    private const string BakedMaterialModel = "models/scene/by-bd045.glb";

    private const int BonesPerVertex = 4;

    private const string MissingModel = "models/scene/missing.glb";

    private const string BakedLinePrefix = "baked ";

    private const int PreloadCount = 10;

    private const double PoseTime = 1.37;

    private const float BakedVertexTolerance = 0.02f;

    private const double MaterialStepSeconds = 0.5;

    private static readonly Vector3 PlacedOrigin = new Vector3(12.5f, 3f, -40.25f);

    private static readonly string[] AnimatedParameters = ["opacity", "uv_transform", "uv_offset", BaseMap];

    [TestCase(FlipbookModel)]
    [TestCase("models/scene/bl-bd001.glb")]
    [TestCase("models/character/0000000000.glb")]
    public async Task Material_textures_have_mipmaps(string contentPath)
    {
        var model = await InstantiateImported(contentPath);

        var textures = ReadBaseMaps(model).ToList();

        AssertThat(textures).IsNotEmpty();

        foreach (var texture in textures)
        {
            AssertThat(texture.GetImage().HasMipmaps()).IsTrue();
        }
    }

    [TestCase]
    public async Task Flipbook_frames_share_base_color_textures_with_mipmaps()
    {
        var model = await InstantiateImported(FlipbookModel);

        var player = model.GetNode<AnimationPlayer>("MaterialAnimationPlayer");
        var animation = player.GetAnimation("materials");
        var track = Enumerable.Range(0, animation.GetTrackCount())
            .First(index => animation.TrackGetPath(index).ToString().EndsWith($"shader_parameter/{BaseMap}"));

        var frames = Enumerable.Range(0, animation.TrackGetKeyCount(track))
            .Select(key => animation.TrackGetKeyValue(track, key).As<Texture2D>())
            .ToList();

        AssertThat(ReadBaseMaps(model).Any(texture => ReferenceEquals(texture, frames[0]))).IsTrue();

        foreach (var frame in frames)
        {
            AssertThat(frame.GetImage().HasMipmaps()).IsTrue();
        }
    }

    [TestCase]
    public async Task Uv_animation_crossfades_from_the_cell_of_a_frame_to_the_cell_of_the_next_frame()
    {
        var animation = (await InstantiateImported(LandingSignModel)).GetNode<AnimationPlayer>("MaterialAnimationPlayer")
            .GetAnimation("materials");

        var offset = ReadTrack(animation, UvOffset, LegacyFrameSeconds * 4.5).AsVector2();
        var nextOffset = ReadTrack(animation, UvOffsetNext, LegacyFrameSeconds * 4.5).AsVector2();
        var blend = ReadTrack(animation, UvBlend, LegacyFrameSeconds * 4.5).AsSingle();

        AssertThat(offset.X).IsEqualApprox(0f, 0.0001f);
        AssertThat(nextOffset.X).IsEqualApprox(-0.333f, 0.0001f);
        AssertThat(blend).IsEqualApprox(0.5f, 0.01f);
    }

    [TestCase]
    public async Task Uv_animation_blend_starts_at_zero_at_each_frame()
    {
        var animation = (await InstantiateImported(LandingSignModel)).GetNode<AnimationPlayer>("MaterialAnimationPlayer")
            .GetAnimation("materials");

        var offset = ReadTrack(animation, UvOffset, LegacyFrameSeconds * 5).AsVector2();
        var blend = ReadTrack(animation, UvBlend, LegacyFrameSeconds * 5).AsSingle();

        AssertThat(offset.X).IsEqualApprox(-0.333f, 0.0001f);
        AssertThat(blend).IsEqualApprox(0f, 0.01f);
    }

    [TestCase]
    public async Task Instances_of_one_part_model_share_one_skin()
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        var items = await content.TableReader.ReadItems();

        characters.TryGetById(LanceTypeId, out var lance);

        var partPaths = ((PlayerBody)lance!.Body).DefaultItemIds.Values
            .Select(id => items.TryGetById(id, out var item) ? item.ModelPathFor(lance.Body.RigId) : null)
            .Where(path => !string.IsNullOrEmpty(path))
            .ToList();

        await Task.WhenAll(partPaths.Select(path =>
            content.ModelFactory.ImportCharacter(path!, ImportLevel.Needed, default)));

        var skinned = partPaths
            .Select(path => new SkinnedPart(path!,
                FindSkin(AutoFree(content.ModelFactory.InstantiateCharacter(path!)!))))
            .First(part => part.Skin != null);
        var second = FindSkin(AutoFree(content.ModelFactory.InstantiateCharacter(skinned.Path)!));

        AssertThat(ReferenceEquals(skinned.Skin, second)).IsTrue();
    }

    [TestCase(NodeAnimatedModel)]
    [TestCase(TwoSkinModel)]
    [TestCase(ClipLengthsModel)]
    public async Task Baked_scene_object_has_no_animation_player_or_skeleton(string contentPath)
    {
        await TestContent.ServerContent.ModelFactory.ImportSceneObject(contentPath, ImportLevel.Needed);

        var model = AutoFree(TestContent.ServerContent.ModelFactory.InstantiateSceneObject(contentPath)!)!;

        AssertThat(FindBakedMeshes(model)).IsNotEmpty();
        AssertThat(model.FindChildren("*", nameof(AnimationPlayer), owned: false)).IsEmpty();
        AssertThat(model.FindChildren("*", nameof(Skeleton3D), owned: false)).IsEmpty();
    }

    [TestCase(NodeAnimatedModel)]
    [TestCase(TwoSkinModel)]
    [TestCase(ClipLengthsModel)]
    public async Task Baked_scene_object_pose_equals_animation_player_pose(string contentPath)
    {
        var factory = TestContent.ServerContent.ModelFactory;
        var root = ((SceneTree)Engine.GetMainLoop()).Root;

        await factory.ImportSceneObject(contentPath, ImportLevel.Needed);

        var baked = AutoFree(factory.InstantiateSceneObject(contentPath)!)!;
        var reference = await InstantiateImported(contentPath);

        root.AddChild(baked);
        root.AddChild(reference);
        baked.Position = PlacedOrigin;

        await WaitForFrames(1);

        SeekPlayers(reference, PoseTime + SkinningShader.MeasurePhase(PlacedOrigin));

        var meshes = FindBakedMeshes(baked);

        AssertThat(meshes).IsNotEmpty();

        foreach (var mesh in meshes)
        {
            var source = (MeshInstance3D)reference.FindChild(mesh.Name, owned: false)!;
            var expected = ReadPosedVertices(source, reference);
            var actual = ReadBakedVertices(mesh, PlacedOrigin, PoseTime);
            var distance = expected.Zip(actual, (from, to) => from.DistanceTo(to)).Max();

            AssertThat(actual.Count).IsEqual(expected.Count);
            AssertThat(distance).OverrideFailureMessage(
                $"a vertex of {mesh.Name} is {distance} m from the pose of the animation player").IsLessEqual(
                BakedVertexTolerance);
        }
    }

    [TestCase]
    public async Task Instances_of_a_scene_object_share_one_material_animation_player()
    {
        var factory = TestContent.ServerContent.ModelFactory;
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var before = CountMaterialPlayers(root);

        await factory.ImportSceneObject(BakedMaterialModel, ImportLevel.Needed);

        var first = AutoFree(factory.InstantiateSceneObject(BakedMaterialModel)!)!;
        var second = AutoFree(factory.InstantiateSceneObject(BakedMaterialModel)!)!;

        root.AddChild(first);
        root.AddChild(second);

        await WaitForFrames(2);

        var start = ReadMaterialValues(first);

        await root.ToSignal(root.GetTree().CreateTimer(MaterialStepSeconds), Timer.SignalName.Timeout);

        AssertThat(CountMaterialPlayers(first) + CountMaterialPlayers(second)).IsEqual(0);
        AssertThat(CountMaterialPlayers(root) - before).IsEqual(1);
        AssertThat(ReadMaterialValues(first).SequenceEqual(start)).OverrideFailureMessage(
            $"the animated material values stay at {string.Join(", ", start)}").IsFalse();
    }

    [TestCase]
    public async Task Removed_scene_object_frees_its_material_animation_player()
    {
        var factory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var before = CountMaterialPlayers(root);

        await factory.ImportSceneObject(BakedMaterialModel, ImportLevel.Needed);
        await WaitForFrames(1);

        AssertThat(CountMaterialPlayers(root) - before).IsEqual(1);

        factory.RemoveSceneObjectsExcept(new HashSet<string>());
        await WaitForFrames(1);

        AssertThat(CountMaterialPlayers(root)).IsEqual(before);
        AssertThat(factory.InstantiateSceneObject(BakedMaterialModel)).IsNull();
    }

    [TestCase]
    public async Task Cancelled_request_does_not_import()
    {
        using var log = new CaptureLog();
        using var cancellation = new CancellationTokenSource();
        var factory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);

        cancellation.Cancel();

        var started = factory.ImportSceneObject(NodeAnimatedModel, ImportLevel.Preload, cancellation.Token);
        var missing = factory.ImportSceneObject(MissingModel, ImportLevel.Preload, cancellation.Token);

        await Task.WhenAll(started, missing).ContinueWith(_ => { });

        AssertThat(missing.IsCanceled).IsTrue();
        AssertThat(log.Errors).IsEmpty();
    }

    [TestCase]
    public async Task Needed_work_goes_before_preload_work()
    {
        var folder = TestContent.ServerContent.ContentRoot.Folder;
        var factory = new ModelFactory(folder);
        var preloads = Directory.GetFiles(Path.Combine(folder, "models", "scene"), "*.glb")
            .Select(Path.GetFileName)
            .Where(name => name != Path.GetFileName(NodeAnimatedModel))
            .Take(PreloadCount)
            .Select(name => factory.ImportSceneObject($"models/scene/{name}", ImportLevel.Preload))
            .ToList();

        await factory.ImportSceneObject(NodeAnimatedModel, ImportLevel.Needed);

        AssertThat(preloads.Count(preload => !preload.IsCompleted)).IsGreater(0);

        await Task.WhenAll(preloads);
    }

    [TestCase]
    public async Task File_that_several_requests_need_imports_once()
    {
        using var log = new CaptureLog();
        var factory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var first = factory.ImportSceneObject(NodeAnimatedModel, ImportLevel.Preload);
        var second = factory.ImportSceneObject(NodeAnimatedModel, ImportLevel.Needed);

        await Task.WhenAll(first, second);

        AssertThat(second).IsSame(first);
        AssertThat(log.Messages.Count(message => message.StartsWith(BakedLinePrefix)
                                                 && message.Contains(NodeAnimatedModel))).IsEqual(1);
    }

    private static async Task<Node3D> InstantiateImported(string contentPath)
    {
        await TestContent.ServerContent.ModelFactory.Import(contentPath, ImportLevel.Needed, default);

        return AutoFree(TestContent.ServerContent.ModelFactory.Instantiate(contentPath)!)!;
    }

    private record SkinnedPart(string Path, Skin? Skin);

    private static List<MeshInstance3D> FindBakedMeshes(Node model)
    {
        return model.GetChildren().OfType<MeshInstance3D>()
            .Where(mesh => mesh.Mesh.SurfaceGetMaterial(0) is ShaderMaterial material
                           && material.GetShaderParameter(BoneFrames).VariantType != Variant.Type.Nil)
            .ToList();
    }

    private static void SeekPlayers(Node model, double time)
    {
        foreach (var player in model.GetChildren().OfType<AnimationPlayer>())
        {
            if (!player.Name.ToString().StartsWith(TopAnimationExtension.AnimationPlayerName)
                || string.IsNullOrEmpty(player.Autoplay))
            {
                continue;
            }

            var animation = player.GetAnimation(player.Autoplay);

            player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            player.Play(player.Autoplay);
            player.Seek(time % animation.Length, update: true);
        }
    }

    private static List<Vector3> ReadPosedVertices(MeshInstance3D mesh, Node3D model)
    {
        var toModel = MeasureRelative(mesh, model);
        var skeleton = mesh.Skin == null ? null : mesh.GetNode<Skeleton3D>(mesh.Skeleton);
        var vertices = new List<Vector3>();

        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            var arrays = mesh.Mesh.SurfaceGetArrays(surface);
            var positions = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();

            if (skeleton == null)
            {
                vertices.AddRange(positions.Select(vertex => toModel * vertex));

                continue;
            }

            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();

            for (var vertex = 0; vertex < positions.Length; vertex++)
            {
                var skinned = Vector3.Zero;

                for (var influence = 0; influence < BonesPerVertex; influence++)
                {
                    var index = vertex * BonesPerVertex + influence;

                    if (weights[index] > 0f)
                    {
                        var bind = bones[index];
                        var bone = skeleton.FindBone(mesh.Skin!.GetBindName(bind));

                        skinned += skeleton.GetBoneGlobalPose(bone) * mesh.Skin.GetBindPose(bind) * positions[vertex]
                                   * weights[index];
                    }
                }

                vertices.Add(toModel * skinned);
            }
        }

        return vertices;
    }

    private static List<Vector3> ReadBakedVertices(MeshInstance3D mesh, Vector3 origin, double time)
    {
        var frames = ((ShaderMaterial)mesh.Mesh.SurfaceGetMaterial(0)).GetShaderParameter(BoneFrames)
            .As<Texture2D>().GetImage();
        var vertices = new List<Vector3>();

        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            var arrays = mesh.Mesh.SurfaceGetArrays(surface);
            var positions = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();

            for (var vertex = 0; vertex < positions.Length; vertex++)
            {
                var skinned = Vector3.Zero;

                for (var influence = 0; influence < BonesPerVertex; influence++)
                {
                    var index = vertex * BonesPerVertex + influence;

                    if (weights[index] > 0f)
                    {
                        skinned += SkinningShader.PoseLooped(frames, bones[index], origin, time) * positions[vertex]
                                   * weights[index];
                    }
                }

                vertices.Add(skinned);
            }
        }

        return vertices;
    }

    private static Transform3D MeasureRelative(Node3D node, Node ancestor)
    {
        var relative = Transform3D.Identity;

        for (var current = node; current != null && current != ancestor; current = current.GetParentOrNull<Node3D>())
        {
            relative = current.Transform * relative;
        }

        return relative;
    }

    private static int CountMaterialPlayers(Node node)
    {
        return node.FindChildren(MaterialPlayerPattern, nameof(AnimationPlayer), owned: false).Count;
    }

    private static List<string> ReadMaterialValues(Node model)
    {
        return model.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount())
                .Select(surface => mesh.Mesh.SurfaceGetMaterial(surface)))
            .OfType<ShaderMaterial>()
            .SelectMany(material => AnimatedParameters.Select(name => material.GetShaderParameter(name).ToString()))
            .ToList();
    }

    private static Variant ReadTrack(Animation animation, string parameter, double time)
    {
        var track = Enumerable.Range(0, animation.GetTrackCount())
            .First(index => animation.TrackGetPath(index).ToString().EndsWith($"shader_parameter/{parameter}"));

        return animation.ValueTrackInterpolate(track, time);
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private static Skin? FindSkin(Node? model)
    {
        return model?.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Select(mesh => mesh.Skin)
            .FirstOrDefault(skin => skin != null);
    }

    private static IEnumerable<Texture2D> ReadBaseMaps(Node node)
    {
        if (node is MeshInstance3D { Mesh: { } mesh })
        {
            for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                if (mesh.SurfaceGetMaterial(surface) is ShaderMaterial material
                    && material.GetShaderParameter(BaseMap).As<Texture2D>() is { } texture)
                {
                    yield return texture;
                }
            }
        }

        foreach (var child in node.GetChildren())
        {
            foreach (var texture in ReadBaseMaps(child))
            {
                yield return texture;
            }
        }
    }
}
