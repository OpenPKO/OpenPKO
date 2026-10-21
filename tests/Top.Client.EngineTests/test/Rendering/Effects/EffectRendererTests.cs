using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Rendering.Lights;
using Top.Client.Features.Maps.Water;
using Top.Client.Rendering.Effects;
using Top.Contracts.Assets.Effects;
using Top.Contracts.Tables.Effects;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Rendering.Effects;

[TestSuite]
[RequireGodotRuntime]
public class EffectRendererTests
{
    private const string Glow = "textures/effect/ffr.png";

    private const string Smoke = "textures/effect/eff0045.png";

    private const int FramesToLoad = 120;

    private const string Splash = "shuihua01";

    private const string SplashTexture = "textures/effect/eff0049.png";

    private const int FairyEffect = 514;

    private const string FairyMesh = "models/effect/gelf.glb";

    private const float FairyClipLength = 17 / 30f;

    private const int CustomX = 16;

    private const int AgeFrames = 5;

    private const int LampLight = 400;

    private static readonly StringName BoneFrames = "bone_frames";

    private static readonly StringName ClipLength = "clip_length";

    private EffectRenderer _renderer = null!;

    [BeforeTest]
    public void AddRenderer()
    {
        _renderer = AutoFree(new EffectRenderer())!;
        _renderer.Setup(TestContent.ServerContent.TextureCache, TestContent.ServerContent.ModelFactory,
            TestContent.ServerContent.EffectLibrary, TestContent.ServerContent.TableReader);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_renderer);
    }

    private static DrawKey Key(string texture, BlendClass blend, bool billboard = false)
    {
        return new DrawKey(BuiltInMesh.RectPlane, texture, blend, billboard, BaseMaterial3D.TextureFilterEnum.Linear);
    }

    private static SubEffectDefinition Track(DrawKey key, Vector3 position)
    {
        return new SubEffectDefinition([key], [new SubEffectKey(1f, Vector3.One, Vector3.Zero, position, Colors.White)]);
    }

    private static ModelEffectDefinition GlowAndSmoke()
    {
        return new ModelEffectDefinition([
            Track(Key(Glow, BlendClass.Additive), Vector3.Up),
            Track(Key(Smoke, BlendClass.Normal, billboard: true), Vector3.Zero)
        ]);
    }

    private async Task WaitForDraws(int drawCount)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < FramesToLoad && _renderer.DrawCount < drawCount; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private static ParticleEffectDefinition FallingDrop(string hitEffect)
    {
        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(Key(Smoke, BlendClass.Normal, billboard: true),
                [new ParticleKey(1, Colors.White, Vector3.Zero)])
            {
                SpawnKind = SpawnKind.Burst,
                OriginKind = OriginKind.BoxCenter,
                VelocityKind = VelocityKind.Direction,
                Speed = 10,
                Direction = Vector3.Down,
                MotionKind = MotionKind.Linear,
                EndKind = EndKind.GroundContact,
                HitEffect = hitEffect,
                Life = 0,
            }
        ]);
    }

    private async Task WaitFor(Func<bool> condition)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < FramesToLoad && !condition(); frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private MultiMeshInstance3D[] Views()
    {
        return _renderer.GetChildren().OfType<MultiMeshInstance3D>().ToArray();
    }

    private class FakeWeapon : IFollowedItem
    {
        public Transform3D GetBodyTransform()
        {
            return Transform3D.Identity;
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            return new Transform3D(Basis.Identity, Vector3.Up * dummyId);
        }
    }

    private class FlatGround(float height) : ITerrain
    {
        public float GroundHeightAt(float x, float z)
        {
            return height;
        }
    }

    private class FakeBody(Vector3 position) : IFollowedObject
    {
        public Transform3D GetBodyTransform()
        {
            return new Transform3D(Basis.Identity, position);
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            return null;
        }
    }

    [TestCase]
    public async Task A_strip_draws_as_one_mesh_with_a_vertex_pair_for_each_sample()
    {
        var strip = new StripDefinition(
            new DrawKey(DrawKey.StripMesh, Glow, BlendClass.Additive, Billboard: false,
                BaseMaterial3D.TextureFilterEnum.Linear),
            StartDummy: 0, EndDummy: 1, MaxSamples: 50, Interval: 0, Life: 0.5f, Colors.White);

        _renderer.Manager.Start(new ParticleEffectDefinition([], [strip]), new FakeWeapon(), FollowMode.None, 0,
            loops: false);

        await WaitForDraws(1);

        var mesh = (ImmediateMesh)_renderer.GetChildren().OfType<MeshInstance3D>().Single().Mesh;

        AssertThat(mesh.GetSurfaceCount()).IsEqual(1);
        AssertThat(mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length)
            .IsEqual(_renderer.Manager.Strips.Single().Samples.Length * 2);
    }

    private static ParticleEffectDefinition Shadow(BlendClass blend)
    {
        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(Key(Smoke, blend) with { Mesh = DrawKey.DecalMesh },
                [new ParticleKey(5, new Color(1, 1, 1, 0.5f), Vector3.Zero)])
            {
                SpawnKind = SpawnKind.OneShot,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                Life = 10,
            }
        ]);
    }

    private Decal[] ShownDecals()
    {
        return _renderer.GetChildren().OfType<Decal>().Where(decal => decal.Visible).ToArray();
    }

    [TestCase]
    public async Task A_decal_draws_as_a_godot_decal_with_its_texture_size_and_colour()
    {
        _renderer.Manager.Start(Shadow(BlendClass.Normal), new Transform3D(Basis.Identity, new Vector3(1, 0, 2)),
            loops: false);

        await WaitFor(() => ShownDecals().Length > 0);

        var decal = ShownDecals().Single();

        AssertThat(decal.Position).IsEqual(new Vector3(1, 0, 2));
        AssertThat(decal.Size.X).IsEqual(5f);
        AssertThat(decal.Size.Z).IsEqual(5f);
        AssertThat(decal.Modulate.A).IsEqualApprox(0.5f, 0.0001f);
        AssertThat(decal.TextureAlbedo).IsNotNull();
        AssertThat(decal.TextureEmission).IsNull();
        AssertThat(_renderer.DrawCount).IsEqual(1);
    }

    [TestCase]
    public async Task An_additive_decal_adds_its_texture_as_emission()
    {
        _renderer.Manager.Start(Shadow(BlendClass.Additive), Transform3D.Identity, loops: false);

        await WaitFor(() => ShownDecals().Length > 0);

        var decal = ShownDecals().Single();

        AssertThat(decal.TextureEmission).IsNotNull();
        AssertThat(decal.AlbedoMix).IsEqual(0f);
    }

    [TestCase]
    public async Task A_stopped_decal_hides()
    {
        var id = _renderer.Manager.Start(Shadow(BlendClass.Normal), Transform3D.Identity, loops: false);

        await WaitFor(() => ShownDecals().Length > 0);

        _renderer.Manager.Stop(id);

        await WaitForFrames(1);

        AssertThat(ShownDecals()).IsEmpty();
    }

    [TestCase]
    public async Task An_effect_with_a_light_id_lights_the_ground_under_its_emitter_with_the_point_light_until_it_ends()
    {
        _renderer.Manager.Terrain = new FlatGround(0.5f);

        var entry = new EffectEntry { Id = 1, ParticleEffect = Splash, LightId = LampLight, Loops = true };
        var id = await _renderer.Start(entry, new FakeBody(new Vector3(3, 1, 2)), FollowMode.None, 0, loops: true);

        await WaitFor(() => _renderer.GetChildren().OfType<SceneLight>().Any());
        await WaitForFrames(1);

        var light = _renderer.GetChildren().OfType<SceneLight>().Single();

        AssertThat(light.LightColor.G).IsGreater(Color.Color8(0, 255, 0).G * 0.7f);
        AssertThat(light.OmniRange).IsEqual(10f);
        AssertThat(light.Position).IsEqual(new Vector3(3, 0.5f, 2));

        _renderer.Manager.Stop(id!.Value);

        await WaitForFrames(2);

        AssertThat(_renderer.GetChildren().OfType<OmniLight3D>().Any()).IsFalse();
    }

    [TestCase]
    public async Task Each_draw_key_draws_with_one_multimesh_of_all_its_instances()
    {
        _renderer.Manager.Start(GlowAndSmoke(), Transform3D.Identity, loops: true);
        _renderer.Manager.Start(GlowAndSmoke(), new Transform3D(Basis.Identity, Vector3.Right), loops: true);

        await WaitForDraws(2);

        var views = Views();
        var batches = _renderer.Manager.Batches;

        AssertThat(_renderer.DrawCount).IsEqual(2);
        AssertThat(views.Length).IsEqual(2);

        for (var i = 0; i < views.Length; i++)
        {
            AssertThat(views[i].Multimesh.VisibleInstanceCount).IsEqual(2);
            AssertThat(views[i].Multimesh.CustomAabb).IsEqual(batches[i].Bounds);
        }
    }

    [TestCase]
    public async Task A_batch_uploads_the_instances_it_draws_not_its_particle_count()
    {
        const int particleCount = 200;

        _renderer.Manager.Start(new ParticleEffectDefinition([
            new ParticleSystemDefinition(Key(Smoke, BlendClass.Normal, billboard: true),
                [new ParticleKey(1, Colors.White, Vector3.Zero)])
            {
                ParticleCount = particleCount,
                SpawnKind = SpawnKind.Continuous,
                SpawnInterval = 10,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                Life = 100,
            }
        ]), Transform3D.Identity, loops: true);

        await WaitForDraws(1);
        await WaitForFrames(1);

        var multimesh = Views().Single().Multimesh;

        AssertThat(multimesh.VisibleInstanceCount).IsEqual(1);
        AssertThat(multimesh.InstanceCount).IsEqual(1);
    }

    [TestCase]
    public async Task A_cylinder_and_an_opaque_sub_effect_draw_with_custom_data()
    {
        var cylinder = Key(Glow, BlendClass.Additive) with { Mesh = BuiltInMesh.Cylinder, Segments = 8 };
        var opaque = Key(Smoke, BlendClass.Normal) with { Alpha = false };

        _renderer.Manager.Start(new ModelEffectDefinition([
            new SubEffectDefinition([cylinder],
                [new SubEffectKey(1f, Vector3.One, Vector3.Zero, Vector3.Zero, Colors.White, new Vector3(1, 2, 3))]),
            Track(opaque, Vector3.Zero)
        ]), Transform3D.Identity, loops: true);

        await WaitForDraws(2);

        AssertThat(_renderer.DrawCount).IsEqual(2);

        foreach (var view in Views())
        {
            AssertThat(view.Multimesh.UseCustomData).IsTrue();
            AssertThat(view.Multimesh.VisibleInstanceCount).IsEqual(1);
        }
    }

    [TestCase]
    public async Task An_effect_mesh_draws_its_converted_model_with_the_bounds_of_the_mesh()
    {
        _renderer.Manager.Start(new ModelEffectDefinition([
            Track(Key(Glow, BlendClass.Additive) with { Mesh = "models/effect/dirk.glb" }, Vector3.Zero)
        ]), Transform3D.Identity, loops: true);

        await WaitForDraws(1);

        var mesh = Views().Single().Multimesh.Mesh;
        var batch = _renderer.Manager.Batches.Single();

        AssertThat(_renderer.DrawCount).IsEqual(1);
        AssertThat(batch.MeshBounds).IsEqual(mesh.GetAabb());
        AssertThat(batch.MeshBounds.HasSurface()).IsTrue();
        AssertThat(Views().Single().Multimesh.CustomAabb).IsEqual(batch.Bounds);
    }

    [TestCase]
    public async Task A_fairy_draws_its_wing_clip_from_the_effect_age()
    {
        await _renderer.Start(FairyEffect, Transform3D.Identity);

        await WaitFor(() => FindFairyBatch() is { IsAnimated: true, Count: > 0 });

        var batch = FindFairyBatch()!;
        var firstAge = batch.Instances[CustomX];

        await WaitForFrames(AgeFrames);

        var view = Views()[_renderer.Manager.Batches.ToList().IndexOf(batch)];
        var material = (ShaderMaterial)view.MaterialOverride;
        var factory = TestContent.ServerContent.ModelFactory;
        var bakedBounds = EffectMesh.Create(AutoFree(factory.Instantiate(FairyMesh)!)!, FairyMesh)!.Bounds;

        AssertThat(batch.Instances[CustomX]).IsGreater(firstAge);
        AssertThat(material.GetShaderParameter(BoneFrames).As<Texture2D>()).IsNotNull();
        AssertThat(material.GetShaderParameter(ClipLength).AsSingle()).IsEqualApprox(FairyClipLength, 0.0001f);
        AssertThat(batch.MeshBounds).IsEqual(bakedBounds);
        AssertThat(batch.MeshBounds).IsNotEqual(view.Multimesh.Mesh.GetAabb());
    }

    private EffectBatch? FindFairyBatch()
    {
        return _renderer.Manager.Batches.FirstOrDefault(batch => batch.Key.Mesh == FairyMesh);
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    [TestCase]
    public async Task A_particle_that_touches_the_ground_starts_its_hit_effect_from_the_content()
    {
        _renderer.Manager.Start(FallingDrop(Splash), new Transform3D(Basis.Identity, new Vector3(0, 0.5f, 0)),
            loops: false);

        await WaitFor(() => _renderer.Manager.Batches.Any(batch => batch.Key.Texture == SplashTexture
                                                                    && batch.Count > 0));

        AssertThat(_renderer.Manager.Batches.Single(batch => batch.Key.Texture == SplashTexture).Count)
            .IsGreater(0);
    }

    [TestCase]
    public async Task A_hit_effect_that_does_not_load_is_logged_one_time()
    {
        using var log = new CaptureLog();

        _renderer.Manager.Start(FallingDrop("gone"), new Transform3D(Basis.Identity, new Vector3(0, 0.5f, 0)),
            loops: false);
        _renderer.Manager.Start(FallingDrop("gone"), new Transform3D(Basis.Identity, new Vector3(2, 0.5f, 0)),
            loops: false);

        await WaitFor(() => log.Warnings.Any(warning => warning.Contains("hit effect 'gone'")));

        AssertThat(log.Warnings.Count(warning => warning.Contains("hit effect 'gone'"))).IsEqual(1);
    }

    [TestCase]
    public async Task Effects_draw_after_water()
    {
        var water = await WaterMaterialReader.Read(TestContent.ServerContent.ContentRoot.Source);

        _renderer.Manager.Start(GlowAndSmoke(), Transform3D.Identity, loops: true);

        await WaitForDraws(2);

        AssertThat(Views().Length).IsEqual(2);

        foreach (var view in Views())
        {
            AssertThat(view.MaterialOverride.RenderPriority).IsGreater(water.RenderPriority);
        }
    }

    [TestCase]
    public async Task An_additive_glow_draws_after_a_blended_effect()
    {
        _renderer.Manager.Start(GlowAndSmoke(), Transform3D.Identity, loops: true);

        await WaitForDraws(2);

        var views = Views();
        var batches = _renderer.Manager.Batches;
        var glow = views[batches.ToList().FindIndex(batch => batch.Key.Blend == BlendClass.Additive)];
        var smoke = views[batches.ToList().FindIndex(batch => batch.Key.Blend == BlendClass.Normal)];

        AssertThat(glow.MaterialOverride.RenderPriority).IsGreater(smoke.MaterialOverride.RenderPriority);
    }
}
