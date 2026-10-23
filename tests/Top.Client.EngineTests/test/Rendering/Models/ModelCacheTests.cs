using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Models.Materials;
using Top.Contracts.Tables.Characters.Bodies;
using Top.Contracts.Tables.Rigs;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Rendering.Models;

[TestSuite]
[RequireGodotRuntime]
public class ModelCacheTests
{
    private const int LanceTypeId = 1;

    private const string HeldItem = "models/item/00255170.glb";

    private const string OtherItem = "models/item/00255171.glb";

    private const string ChangedItem = "models/item/changed.glb";

    private const string ChangedImage = "textures/item/00255170.png";

    private const string BaseMap = "base_map";

    private static readonly string[] ItemImages = [ChangedImage, "textures/item/1.png"];

    private const string VersionSetting = "application/config/version";

    private const string BakedLinePrefix = "baked ";

    private const string NodeAnimatedModel = "models/scene/bl-bd013.glb";

    private const string TwoSkinModel = "models/scene/nml-bd083.glb";

    private const string ClipLengthsModel = "models/scene/cc-bd007.glb";

    private const string BakedMaterialModel = "models/scene/by-bd045.glb";

    private const string MaterialPlayerPattern = "MaterialAnimationPlayer*";

    private const double MaterialStepSeconds = 0.5;

    private const int WarmUpCount = 10;

    private static readonly string[] AnimatedParameters = ["opacity", "uv_transform", "uv_offset", BaseMap];

    private readonly List<ModelFactory> _factories = [];

    private string _cacheFolder = null!;

    [BeforeTest]
    public void CreateCacheFolder()
    {
        _cacheFolder = $"user://model_cache_tests/{Guid.NewGuid():N}";
    }

    [AfterTest]
    public async Task DeleteCacheFolder()
    {
        await Task.WhenAll(_factories.Select(factory => factory.WaitForCacheWrites()));
        _factories.Clear();

        var folder = ProjectSettings.GlobalizePath(_cacheFolder);

        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestCase]
    public async Task Worn_parts_and_held_items_load_from_the_cache_in_a_new_factory()
    {
        var lance = await ReadLance();
        var rig = lance.Rig;
        var partPaths = lance.PartPaths;
        var paths = partPaths.Append(HeldItem).ToList();
        var first = CreateFactory(ContentFolder);

        await ImportOneByOne(paths, path => first.ImportWornPart(rig, path, ImportLevel.Needed, default));
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await ImportOneByOne(paths, path => second.ImportWornPart(rig, path, ImportLevel.Needed, default));

        foreach (var path in paths)
        {
            var imported = AutoFree(first.InstantiateBaked(path, rig.SkeletonPath)!)!;
            var loaded = AutoFree(second.InstantiateBaked(path, rig.SkeletonPath)!)!;

            AssertThat(imported.SceneFilePath).IsEmpty();
            AssertThat(loaded.SceneFilePath).OverrideFailureMessage($"{path} did not load from the cache")
                .StartsWith(_cacheFolder);
            AssertSameModel(path, imported, loaded);
        }
    }

    [TestCase]
    public async Task Materials_loaded_from_the_cache_share_one_shader_for_each_variant()
    {
        var lance = await ReadLance();
        var rig = lance.Rig;
        var partPaths = lance.PartPaths;
        var paths = partPaths.Append(HeldItem).Append(OtherItem).ToList();
        var first = CreateFactory(ContentFolder);

        await ImportOneByOne(paths, path => first.ImportBaked(path, rig.SkeletonPath, ImportLevel.Needed, default));
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await ImportOneByOne(paths, path => second.ImportBaked(path, rig.SkeletonPath, ImportLevel.Needed, default));

        var shaders = paths
            .SelectMany(path => ReadMaterials(AutoFree(second.InstantiateBaked(path, rig.SkeletonPath)!)!))
            .Select(material => material.Shader)
            .ToList();

        AssertThat(shaders).IsNotEmpty();

        foreach (var variant in shaders.GroupBy(shader => shader.Code))
        {
            AssertThat(variant.Distinct().Count()).IsEqual(1);
        }
    }

    [TestCase]
    public async Task Models_that_use_one_image_share_one_texture_from_the_cache()
    {
        var rig = (await ReadLance()).Rig;
        string[] paths = [HeldItem, OtherItem];
        var first = CreateFactory(ContentFolder);

        await ImportOneByOne(paths, path => first.ImportBaked(path, rig.SkeletonPath, ImportLevel.Needed, default));
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await ImportOneByOne(paths, path => second.ImportBaked(path, rig.SkeletonPath, ImportLevel.Needed, default));

        var textures = paths
            .Select(path => ReadMaterials(AutoFree(second.InstantiateBaked(path, rig.SkeletonPath)!)!)
                .Select(material => material.GetShaderParameter(BaseMap).As<Texture2D>())
                .First())
            .ToList();

        AssertThat(textures[0]).IsNotNull();
        AssertThat(textures[1]).IsSame(textures[0]);
    }

    [TestCase]
    public async Task Warm_up_saves_the_model_to_the_cache_and_does_not_keep_it()
    {
        var rig = (await ReadLance()).Rig;
        var first = CreateFactory(ContentFolder);

        await first.WarmCacheBaked(HeldItem, rig.SkeletonPath, default);
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await second.ImportBaked(HeldItem, rig.SkeletonPath, ImportLevel.Needed, default);

        AssertThat(first.InstantiateBaked(HeldItem, rig.SkeletonPath)).IsNull();
        AssertThat(AutoFree(second.InstantiateBaked(HeldItem, rig.SkeletonPath)!)!.SceneFilePath)
            .StartsWith(_cacheFolder);
    }

    [TestCase]
    public async Task Warm_up_of_a_scene_object_saves_it_to_the_cache_and_does_not_keep_it()
    {
        var first = CreateFactory(ContentFolder);

        await first.WarmCacheSceneObject(NodeAnimatedModel, default);
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await second.ImportSceneObject(NodeAnimatedModel, ImportLevel.Needed);

        AssertThat(first.InstantiateSceneObject(NodeAnimatedModel)).IsNull();
        AssertThat(AutoFree(second.InstantiateSceneObject(NodeAnimatedModel)!)!.SceneFilePath)
            .StartsWith(_cacheFolder);
    }

    [TestCase]
    public async Task Warm_up_that_joins_a_cancelled_needed_import_does_not_keep_the_model()
    {
        using var needed = new System.Threading.CancellationTokenSource();
        var first = CreateFactory(ContentFolder);
        var import = first.ImportSceneObject(NodeAnimatedModel, ImportLevel.Needed, needed.Token);
        var warmUp = first.WarmCacheSceneObject(NodeAnimatedModel, default);

        needed.Cancel();

        await Task.WhenAll(import, warmUp);
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await second.ImportSceneObject(NodeAnimatedModel, ImportLevel.Needed);

        AssertThat(first.InstantiateSceneObject(NodeAnimatedModel)).IsNull();
        AssertThat(AutoFree(second.InstantiateSceneObject(NodeAnimatedModel)!)!.SceneFilePath)
            .StartsWith(_cacheFolder);
    }

    [TestCase]
    public async Task Warm_up_of_a_cached_model_writes_nothing()
    {
        var first = CreateFactory(ContentFolder);

        await first.Import(HeldItem, ImportLevel.Needed, default);
        await first.WaitForCacheWrites();

        var textures = Path.Combine(ProjectSettings.GlobalizePath(_cacheFolder), "textures");

        foreach (var texture in Directory.GetFiles(textures))
        {
            File.Delete(texture);
        }

        var second = CreateFactory(ContentFolder);

        await second.WarmCache(HeldItem, default);
        await second.WaitForCacheWrites();

        AssertThat(Directory.GetFiles(textures)).IsEmpty();
        AssertThat(second.Instantiate(HeldItem)).IsNull();
    }

    [TestCase]
    public async Task Needed_work_goes_before_the_warm_up()
    {
        var factory = CreateFactory(ContentFolder);
        var warmUps = Directory.GetFiles(Path.Combine(ContentFolder, "models", "item"), "*.glb")
            .Select(file => $"models/item/{Path.GetFileName(file)}")
            .Where(path => path != HeldItem)
            .Take(WarmUpCount)
            .Select(path => factory.WarmCache(path, default))
            .ToList();

        await factory.Import(HeldItem, ImportLevel.Needed, default);

        AssertThat(warmUps.Count(warmUp => !warmUp.IsCompleted)).IsGreater(0);

        await Task.WhenAll(warmUps);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Needed_request_during_a_warm_up_keeps_the_model(bool isCached)
    {
        var rig = (await ReadLance()).Rig;

        if (isCached)
        {
            var first = CreateFactory(ContentFolder);

            await first.WarmCacheBaked(HeldItem, rig.SkeletonPath, default);
            await first.WaitForCacheWrites();
        }

        var factory = CreateFactory(ContentFolder);
        var warmUp = factory.WarmCacheBaked(HeldItem, rig.SkeletonPath, default);
        var needed = factory.ImportBaked(HeldItem, rig.SkeletonPath, ImportLevel.Needed, default);

        await Task.WhenAll(warmUp, needed);

        AssertThat(AutoFree(factory.InstantiateBaked(HeldItem, rig.SkeletonPath)!)).IsNotNull();
    }

    [TestCase]
    public async Task Rig_bake_loads_from_the_cache_in_a_new_factory()
    {
        var rig = (await ReadLance()).Rig;
        var first = CreateFactory(ContentFolder);
        var imported = await first.BakeRig(rig, ImportLevel.Needed, default);

        await first.WaitForCacheWrites();

        using var log = new CaptureLog();
        var second = CreateFactory(ContentFolder);
        var loaded = await second.BakeRig(rig, ImportLevel.Needed, default);

        AssertThat(imported).IsNotNull();
        AssertThat(loaded).IsNotNull();
        AssertThat(log.Messages.Count(message => message.StartsWith(BakedLinePrefix))).IsEqual(0);
        AssertThat(loaded!.Texture.GetImage().GetData().SequenceEqual(imported!.Texture.GetImage().GetData()))
            .IsTrue();
        AssertThat(loaded.Clips.OrderBy(clip => clip.Key).SequenceEqual(imported.Clips.OrderBy(clip => clip.Key)))
            .IsTrue();
        AssertThat(loaded.Dummies.Keys).ContainsExactly(imported.Dummies.Keys);
        AssertThat(loaded.Bounds).IsEqual(imported.Bounds);
        AssertThat(loaded.RestBounds).IsEqual(imported.RestBounds);
        AssertThat(loaded.SkeletonTransform).IsEqual(imported.SkeletonTransform);
        AssertThat(loaded.Skin.GetBindCount()).IsEqual(imported.Skin.GetBindCount());
    }

    [TestCase]
    public async Task Changed_content_file_imports_again()
    {
        var content = CreateContentCopy();

        try
        {
            var first = CreateFactory(content);

            await first.Import(ChangedItem, ImportLevel.Needed, default);
            await first.WaitForCacheWrites();

            File.Copy(Path.Combine(ContentFolder, OtherItem), Path.Combine(content, ChangedItem), overwrite: true);

            var second = CreateFactory(content);

            await second.Import(ChangedItem, ImportLevel.Needed, default);
            await second.WaitForCacheWrites();

            var reference = CreateFactory(ContentFolder);

            await reference.Import(OtherItem, ImportLevel.Needed, default);

            var changed = AutoFree(second.Instantiate(ChangedItem)!)!;

            AssertThat(changed.SceneFilePath).IsEmpty();
            AssertSameModel(OtherItem, AutoFree(reference.Instantiate(OtherItem)!)!, changed);
        }
        finally
        {
            Directory.Delete(content, recursive: true);
        }
    }

    [TestCase]
    public async Task Changed_image_file_imports_again()
    {
        var content = CreateContentCopy();

        try
        {
            var first = CreateFactory(content);

            await first.Import(ChangedItem, ImportLevel.Needed, default);
            await first.WaitForCacheWrites();

            var image = Path.Combine(content, ChangedImage);
            var changedImage = Image.LoadFromFile(image);

            changedImage.FlipX();
            AssertThat(changedImage.SavePng(image)).IsEqual(Error.Ok);

            var second = CreateFactory(content);

            await second.Import(ChangedItem, ImportLevel.Needed, default);

            var changed = AutoFree(second.Instantiate(ChangedItem)!)!;
            var texture = ReadMaterials(changed).First().GetShaderParameter(BaseMap).As<Texture2D>();

            AssertThat(changed.SceneFilePath).IsEmpty();
            AssertThat(texture.GetImage().GetData().Take(changedImage.GetData().Length)
                .SequenceEqual(changedImage.GetData())).IsTrue();
        }
        finally
        {
            Directory.Delete(content, recursive: true);
        }
    }

    [TestCase]
    public async Task Changed_client_version_imports_again()
    {
        var version = ProjectSettings.GetSetting(VersionSetting);
        var first = CreateFactory(ContentFolder);

        await first.Import(HeldItem, ImportLevel.Needed, default);
        await first.WaitForCacheWrites();

        try
        {
            ProjectSettings.SetSetting(VersionSetting, $"{version.AsString()}-changed");

            var second = CreateFactory(ContentFolder);

            await second.Import(HeldItem, ImportLevel.Needed, default);

            AssertThat(AutoFree(second.Instantiate(HeldItem)!)!.SceneFilePath).IsEmpty();
        }
        finally
        {
            ProjectSettings.SetSetting(VersionSetting, version);
        }
    }

    [TestCase]
    public async Task Cache_file_that_does_not_load_imports_again()
    {
        var first = CreateFactory(ContentFolder);

        await first.Import(HeldItem, ImportLevel.Needed, default);
        await first.WaitForCacheWrites();

        var scenes = Directory.GetFiles(Path.Combine(ProjectSettings.GlobalizePath(_cacheFolder), "scenes"));

        AssertThat(scenes).HasSize(1);

        await File.WriteAllBytesAsync(scenes[0], [1, 2, 3, 4]);

        using var log = new CaptureLog();
        var second = CreateFactory(ContentFolder);

        await second.Import(HeldItem, ImportLevel.Needed, default);

        var model = AutoFree(second.Instantiate(HeldItem)!);

        AssertThat(model).IsNotNull();
        AssertThat(model!.SceneFilePath).IsEmpty();
        AssertThat(log.Warnings.Count(warning => warning.Contains("did not load"))).IsEqual(1);
        AssertSameModel(HeldItem, AutoFree(first.Instantiate(HeldItem)!)!, model);
    }

    [TestCase]
    public async Task Damaged_texture_file_imports_again_and_is_written_again()
    {
        var first = CreateFactory(ContentFolder);

        await first.Import(HeldItem, ImportLevel.Needed, default);
        await first.WaitForCacheWrites();

        var textures = Directory.GetFiles(Path.Combine(ProjectSettings.GlobalizePath(_cacheFolder), "textures"));
        foreach (var texture in textures)
        {
            await File.WriteAllBytesAsync(texture, [1, 2, 3, 4]);
        }

        var second = CreateFactory(ContentFolder);

        await second.Import(HeldItem, ImportLevel.Needed, default);
        await second.WaitForCacheWrites();

        var model = AutoFree(second.Instantiate(HeldItem)!)!;

        AssertThat(model.SceneFilePath).IsEmpty();
        AssertSameModel(HeldItem, AutoFree(first.Instantiate(HeldItem)!)!, model);

        foreach (var texture in textures)
        {
            AssertThat(ResourceLoader.Load<Texture2D>(texture, cacheMode: ResourceLoader.CacheMode.Ignore))
                .OverrideFailureMessage($"{texture} is not written again").IsNotNull();
        }
    }

    [TestCase(NodeAnimatedModel)]
    [TestCase(TwoSkinModel)]
    [TestCase(ClipLengthsModel)]
    public async Task Map_object_loads_from_the_cache_with_the_same_baked_pose(string path)
    {
        using var log = new CaptureLog();
        var first = CreateFactory(ContentFolder);

        await first.ImportSceneObject(path, ImportLevel.Needed);
        await first.WaitForCacheWrites();

        var second = CreateFactory(ContentFolder);

        await second.ImportSceneObject(path, ImportLevel.Needed);

        var imported = AutoFree(first.InstantiateSceneObject(path)!)!;
        var loaded = AutoFree(second.InstantiateSceneObject(path)!)!;

        AssertThat(loaded.SceneFilePath)
            .OverrideFailureMessage($"{path} did not load from the cache: {string.Join("; ", log.Warnings)}")
            .StartsWith(_cacheFolder);
        AssertThat(log.Messages.Count(message => message.StartsWith(BakedLinePrefix))).IsEqual(1);
        AssertThat(ReadMaterials(loaded).Count(material => material.GetShaderParameter(ModelShaderBuilder.BoneFrames).Obj != null))
            .IsGreater(0);
        AssertThat(ReadMeshes(loaded).Select(mesh => mesh.CustomAabb))
            .ContainsExactly(ReadMeshes(imported).Select(mesh => mesh.CustomAabb));
        AssertSameModel(path, imported, loaded);
    }

    [TestCase]
    public async Task Instances_of_a_cached_map_object_share_one_material_animation_player()
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var first = CreateFactory(ContentFolder);

        await first.ImportSceneObject(BakedMaterialModel, ImportLevel.Needed);
        await first.WaitForCacheWrites();
        await WaitForFrames(1);

        var before = CountMaterialPlayers(root);
        var second = CreateFactory(ContentFolder);

        await second.ImportSceneObject(BakedMaterialModel, ImportLevel.Needed);

        var firstInstance = AutoFree(second.InstantiateSceneObject(BakedMaterialModel)!)!;
        var secondInstance = AutoFree(second.InstantiateSceneObject(BakedMaterialModel)!)!;

        root.AddChild(firstInstance);
        root.AddChild(secondInstance);

        await WaitForFrames(2);

        var start = ReadMaterialValues(firstInstance);

        await root.ToSignal(root.GetTree().CreateTimer(MaterialStepSeconds), Timer.SignalName.Timeout);

        AssertThat(firstInstance.SceneFilePath).StartsWith(_cacheFolder);
        AssertThat(CountMaterialPlayers(firstInstance) + CountMaterialPlayers(secondInstance)).IsEqual(0);
        AssertThat(CountMaterialPlayers(root) - before).IsEqual(1);
        AssertThat(ReadMaterialValues(firstInstance).SequenceEqual(start)).OverrideFailureMessage(
            $"the animated material values stay at {string.Join(", ", start)}").IsFalse();
        AssertThat(ReadMaterialValues(secondInstance).SequenceEqual(ReadMaterialValues(firstInstance))).IsTrue();
    }

    private static string ContentFolder => TestContent.ServerContent.ContentRoot.Folder;

    private static int CountMaterialPlayers(Node node)
    {
        return node.FindChildren(MaterialPlayerPattern, nameof(AnimationPlayer), owned: false).Count;
    }

    private static List<string> ReadMaterialValues(Node model)
    {
        return ReadMaterials(model)
            .SelectMany(material => AnimatedParameters.Select(name => material.GetShaderParameter(name).ToString()))
            .ToList();
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private ModelFactory CreateFactory(string contentFolder)
    {
        var factory = new ModelFactory(contentFolder, _cacheFolder);

        _factories.Add(factory);

        return factory;
    }

    private static async Task ImportOneByOne(IEnumerable<string> paths, Func<string, Task> import)
    {
        foreach (var path in paths)
        {
            await import(path);
        }
    }

    private static string CreateContentCopy()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"top_content_{Guid.NewGuid():N}");

        Directory.CreateDirectory(Path.Combine(folder, "models", "item"));
        Directory.CreateDirectory(Path.Combine(folder, "textures", "item"));
        File.Copy(Path.Combine(ContentFolder, HeldItem), Path.Combine(folder, ChangedItem));

        foreach (var image in ItemImages)
        {
            File.Copy(Path.Combine(ContentFolder, image), Path.Combine(folder, image));
        }

        return folder;
    }

    private static async Task<LanceParts> ReadLance()
    {
        var tables = TestContent.ServerContent.TableReader;
        var characters = await tables.ReadCharacters();
        var items = await tables.ReadItems();
        var rigs = await tables.ReadRigs();

        characters.TryGetById(LanceTypeId, out var lance);
        rigs.TryGetById(lance!.Body.RigId, out var rig);

        var partPaths = ((PlayerBody)lance.Body).DefaultItemIds.Values
            .Select(id => items.TryGetById(id, out var item) ? item.ModelPathFor(lance.Body.RigId) : null)
            .OfType<string>()
            .Where(path => path.Length > 0)
            .Distinct()
            .ToList();

        return new LanceParts(rig!, partPaths);
    }

    private static void AssertSameModel(string path, Node3D expected, Node3D actual)
    {
        var expectedMeshes = ReadMeshes(expected);
        var actualMeshes = ReadMeshes(actual);

        AssertThat(actualMeshes.Select(mesh => mesh.Name.ToString()))
            .ContainsExactly(expectedMeshes.Select(mesh => mesh.Name.ToString()));
        AssertThat(expectedMeshes).IsNotEmpty();

        for (var meshIndex = 0; meshIndex < expectedMeshes.Count; meshIndex++)
        {
            var expectedMesh = expectedMeshes[meshIndex];
            var actualMesh = actualMeshes[meshIndex];
            var context = $"{path} {expectedMesh.Name}";

            AssertThat(actualMesh.Mesh.GetSurfaceCount()).IsEqual(expectedMesh.Mesh.GetSurfaceCount());
            AssertSameSkin(context, expectedMesh.Skin, actualMesh.Skin);

            for (var surface = 0; surface < expectedMesh.Mesh.GetSurfaceCount(); surface++)
            {
                var expectedArrays = expectedMesh.Mesh.SurfaceGetArrays(surface);
                var actualArrays = actualMesh.Mesh.SurfaceGetArrays(surface);

                AssertThat(actualArrays.RecursiveEqual(expectedArrays))
                    .OverrideFailureMessage($"{context} surface {surface} has other arrays").IsTrue();
                var expectedMaterial = expectedMesh.Mesh.SurfaceGetMaterial(surface);
                var actualMaterial = actualMesh.Mesh.SurfaceGetMaterial(surface);

                if (expectedMaterial is ShaderMaterial expectedShaderMaterial)
                {
                    AssertSameMaterial(context, expectedShaderMaterial, (ShaderMaterial)actualMaterial);
                }
                else
                {
                    AssertThat(actualMaterial?.GetClass() == expectedMaterial?.GetClass())
                        .OverrideFailureMessage($"{context} surface {surface} has another material").IsTrue();
                }
            }
        }
    }

    private static void AssertSameSkin(string context, Skin? expected, Skin? actual)
    {
        AssertThat(actual == null).OverrideFailureMessage($"{context} has another skin").IsEqual(expected == null);

        if (expected == null || actual == null)
        {
            return;
        }

        AssertThat(actual.GetBindCount()).IsEqual(expected.GetBindCount());

        for (var bind = 0; bind < expected.GetBindCount(); bind++)
        {
            AssertThat(actual.GetBindName(bind)).IsEqual(expected.GetBindName(bind));
            AssertThat(actual.GetBindPose(bind)).IsEqual(expected.GetBindPose(bind));
        }
    }

    private static void AssertSameMaterial(string context, ShaderMaterial expected, ShaderMaterial actual)
    {
        AssertThat(actual.Shader.Code).OverrideFailureMessage($"{context} has another shader")
            .IsEqual(expected.Shader.Code);
        AssertThat(ModelShaderBuilder.ResolveLightShader(actual.Shader)?.Code)
            .OverrideFailureMessage($"{context} has no light layer shader")
            .IsEqual(ModelShaderBuilder.ResolveLightShader(expected.Shader)!.Code);
        AssertThat(ModelShaderBuilder.ResolveShader(actual.Shader, Skinning.Looped)?.Code)
            .IsEqual(ModelShaderBuilder.ResolveShader(expected.Shader, Skinning.Looped)!.Code);

        foreach (var parameter in ModelShaderBuilder.MaterialParameters)
        {
            var expectedValue = expected.GetShaderParameter(parameter);
            var actualValue = actual.GetShaderParameter(parameter);

            if (expectedValue.As<Texture2D>() is { } texture)
            {
                AssertThat(actualValue.As<Texture2D>()?.GetImage().GetData().SequenceEqual(texture.GetImage().GetData())
                           == true).OverrideFailureMessage($"{context} has another {parameter}").IsTrue();
            }
            else
            {
                AssertThat(actualValue.ToString()).OverrideFailureMessage($"{context} has another {parameter}")
                    .IsEqual(expectedValue.ToString());
            }
        }
    }

    private static List<MeshInstance3D> ReadMeshes(Node model)
    {
        return model.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .OrderBy(mesh => model.GetPathTo(mesh).ToString())
            .ToList();
    }

    private static IEnumerable<ShaderMaterial> ReadMaterials(Node model)
    {
        return ReadMeshes(model)
            .SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount()).Select(mesh.Mesh.SurfaceGetMaterial))
            .OfType<ShaderMaterial>();
    }

    private record LanceParts(RigEntry Rig, List<string> PartPaths);
}
