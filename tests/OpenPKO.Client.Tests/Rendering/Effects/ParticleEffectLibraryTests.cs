using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Content;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class ParticleEffectLibraryTests
{
    private const string Texture = "textures/effect/glow.png";

    private const string Mesh = "models/effect/dirk.glb";

    private const string OverLife = """
        [ { "size": 0.5, "color": "#FF800040", "angle": { "x": 90, "y": 0, "z": -45 } },
          { "size": 2, "color": "#FFFFFF00", "angle": { "x": 0, "y": 0, "z": 0 } } ]
        """;

    private const string Box = "\"kind\": \"box\", \"size\": { \"x\": 2, \"y\": 0, \"z\": 4 }";

    private const string Ballistic = "\"kind\": \"ballistic\", \"acceleration\": { \"x\": 0, \"y\": 2, \"z\": 1 }";

    private const string MeshSystem = $$"""
        { "mesh": "RectPlane", "texture": "{{Texture}}", "blend": "additive", "textureFilter": "nearest",
          "particleCount": 20, "billboard": true, "offset": { "x": 0, "y": 1, "z": 2 }, "delay": 0.1,
          "playTime": 0.7, "spawn": { "kind": "burst" }, "origin": { {{Box}} },
          "velocity": { "kind": "randomBox", "speed": 10, "direction": { "x": 0.16, "y": 0.3, "z": -0.1 },
            "randomSigns": true },
          "motion": { {{Ballistic}} },
          "lifetime": { "life": 0.9, "rangeDivisor": 2 }, "overLife": {{OverLife}} }
        """;

    private const string ContinuousSystem = $$"""
        { "mesh": "RectPlane", "texture": "{{Texture}}", "blend": "normal", "textureFilter": "linear",
          "particleCount": 10, "billboard": false, "alignToVelocity": true, "offset": { "x": 0, "y": 0, "z": 0 },
          "delay": 0, "playTime": 2, "stopBehavior": "stopEmitting",
          "spawn": { "kind": "continuous", "interval": 0.05, "duration": 3, "spawnAtStart": true },
          "origin": { "kind": "boxTop", "size": { "x": 2, "y": 1, "z": 4 } },
          "velocity": { "kind": "randomRange", "speed": 3, "direction": { "x": 0.5, "y": 2, "z": 1 },
            "randomSigns": true, "rangeDivisor": 4 },
          "motion": { "kind": "linear", "jitter": { "x": 1, "y": 0.5, "z": 2 } },
          "end": { "kind": "centerDistance", "distance": 0.5 }, "overLife": {{OverLife}} }
        """;

    private const string ModelEffectSystem = $$"""
        { "modelEffect": "glow", "particleCount": 1, "billboard": true, "offset": { "x": 0, "y": 0, "z": 0 },
          "delay": 0, "playTime": 0, "endsWithModelEffect": true, "spawn": { "kind": "single" },
          "origin": { "kind": "boxCenter" }, "motion": { "kind": "none" },
          "lifetime": { "life": 4.5, "rangeDivisor": 1 }, "overLife": {{OverLife}} }
        """;

    private const string Path = "\"path\": { \"speed\": 1.5, \"points\": [ { \"x\": 0, \"y\": 0, \"z\": 0 }, "
                                + "{ \"x\": 1, \"y\": 3, \"z\": 2 } ] }";

    private const string RingSystem = $$"""
        { "mesh": "RectPlane", "texture": "{{Texture}}", "blend": "normal", "textureFilter": "linear",
          "particleCount": 6, "billboard": true, "offset": { "x": 0, "y": 4, "z": 0 }, "delay": 0, "playTime": 0,
          "hitEffect": "spark", "spawn": { "kind": "oneShot" }, "origin": { "kind": "ring", "radius": 1.5 },
          "motion": { "kind": "orbit", "orbitSpeed": -90 }, {{Path}}, "end": { "kind": "pathEnd" },
          "lifetime": { "life": 0.9, "rangeDivisor": 1, "loops": true }, "overLife": {{OverLife}} }
        """;

    private const string DecalSystem = $$"""
        { "decal": true, "texture": "{{Texture}}", "blend": "normal", "textureFilter": "linear",
          "particleCount": 1, "billboard": false, "offset": { "x": 0, "y": 0, "z": 0 }, "delay": 0, "playTime": 5,
          "spawn": { "kind": "oneShot" }, "origin": { "kind": "boxCenter" }, "motion": { "kind": "none" },
          "lifetime": { "life": 6, "rangeDivisor": 1 }, "overLife": {{OverLife}} }
        """;

    private const string SubEffect = $$"""
        { "mesh": "RectPlane", "texture": "{{Texture}}", "blend": "normal", "alpha": true, "billboard": false,
          "rotateToBoard": true, "uvSource": "mesh",
          "keyframes": [ { "time": 1, "scale": { "x": 1, "y": 1, "z": 1 }, "angle": { "x": 0, "y": 0, "z": 0 },
            "position": { "x": 0, "y": 0, "z": 0 }, "color": "#FFFFFFFF" } ] }
        """;

    private MemoryContentSource _content;

    private EffectLibrary _library;

    private CaptureLog _log;

    [SetUp]
    public void CreateLibrary()
    {
        _content = new MemoryContentSource();
        _content.Add(Texture, [1]);
        _content.Add(Mesh, [1]);
        AddModelEffect("glow", SubEffect);
        _library = new EffectLibrary(_content);
        _log = new CaptureLog();
    }

    [TearDown]
    public void RestoreLog()
    {
        _log.Dispose();
    }

    private void AddEffect(string name, params string[] systems)
    {
        AddFile(name, $$"""{ "systems": [ {{string.Join(", ", systems)}} ] }""");
    }

    private void AddFile(string name, string text)
    {
        _content.Add($"effects/particles/{name}.json", Encoding.UTF8.GetBytes(text));
    }

    private void AddModelEffect(string name, params string[] subEffects)
    {
        _content.Add($"effects/models/{name}.json",
            Encoding.UTF8.GetBytes($$"""{ "subEffects": [ {{string.Join(", ", subEffects)}} ] }"""));
    }

    [Test]
    public async Task A_particle_effect_reads_from_its_file_in_the_particle_effect_folder()
    {
        AddEffect("smoke", MeshSystem);

        var effect = await _library.ReadParticleEffect("smoke");
        var system = effect!.Systems.Single();

        Assert.That(system.DrawKey, Is.EqualTo(new DrawKey(BuiltInMesh.RectPlane, Texture, BlendClass.Additive,
            Billboard: true, BaseMaterial3D.TextureFilterEnum.Nearest)));
        Assert.That(system.ModelEffect, Is.Null);
        Assert.That(system.ParticleCount, Is.EqualTo(20));
        Assert.That(effect.ParticleCount, Is.EqualTo(20));
        Assert.That(system.Offset, Is.EqualTo(new Vector3(0, 1, 2)));
        Assert.That(system.Delay, Is.EqualTo(0.1f));
        Assert.That(system.PlayTime, Is.EqualTo(0.7f));
        Assert.That(system.SpawnKind, Is.EqualTo(SpawnKind.Burst));
        Assert.That(system.OriginKind, Is.EqualTo(OriginKind.Box));
        Assert.That(system.BoxSize, Is.EqualTo(new Vector3(2, 0, 4)));
        Assert.That(system.VelocityKind, Is.EqualTo(VelocityKind.RandomBox));
        Assert.That(system.Speed, Is.EqualTo(10));
        Assert.That(system.Direction, Is.EqualTo(new Vector3(0.16f, 0.3f, -0.1f)));
        Assert.That(system.RandomSigns, Is.True);
        Assert.That(system.MotionKind, Is.EqualTo(MotionKind.Ballistic));
        Assert.That(system.Acceleration, Is.EqualTo(new Vector3(0, 2, 1)));
        Assert.That(system.Life, Is.EqualTo(0.9f));
        Assert.That(system.RangeDivisor, Is.EqualTo(2));
        Assert.That(system.OverLife[0].Size, Is.EqualTo(0.5f));
        Assert.That(system.OverLife[0].Color, Is.EqualTo(Color.Color8(255, 128, 0, 64)));
        Assert.That(system.OverLife[0].Angle.DistanceTo(new Vector3(Mathf.Pi / 2, 0, -Mathf.Pi / 4)),
            Is.LessThan(1e-5f));
    }

    [Test]
    public async Task A_continuous_system_reads_its_spawn_stop_alignment_jitter_and_end_and_may_have_no_lifetime()
    {
        AddEffect("snow", ContinuousSystem);

        var system = (await _library.ReadParticleEffect("snow"))!.Systems.Single();

        Assert.That(system.StopBehavior, Is.EqualTo(StopBehavior.StopEmitting));
        Assert.That(system.AlignToVelocity, Is.True);
        Assert.That(system.SpawnKind, Is.EqualTo(SpawnKind.Continuous));
        Assert.That(system.SpawnInterval, Is.EqualTo(0.05f));
        Assert.That(system.SpawnDuration, Is.EqualTo(3));
        Assert.That(system.SpawnAtStart, Is.True);
        Assert.That(system.OriginKind, Is.EqualTo(OriginKind.BoxTop));
        Assert.That(system.VelocityKind, Is.EqualTo(VelocityKind.RandomRange));
        Assert.That(system.VelocityRangeDivisor, Is.EqualTo(4));
        Assert.That(system.MotionKind, Is.EqualTo(MotionKind.Linear));
        Assert.That(system.Jitter, Is.EqualTo(new Vector3(1, 0.5f, 2)));
        Assert.That(system.EndKind, Is.EqualTo(EndKind.CenterDistance));
        Assert.That(system.EndDistance, Is.EqualTo(0.5f));
        Assert.That(system.Life, Is.Zero, "a system with no lifetime has a life of 0");
    }

    [Test]
    public async Task A_system_with_a_model_effect_shows_the_model_effect_and_ends_with_it()
    {
        AddEffect("wing", ModelEffectSystem);

        var system = (await _library.ReadParticleEffect("wing"))!.Systems.Single();

        Assert.That(system.ModelEffect, Is.SameAs(await _library.ReadModelEffect("glow")));
        Assert.That(system.DrawKey, Is.Null);
        Assert.That(system.Billboard, Is.True);
        Assert.That(system.EndsWithModelEffect, Is.True);
        Assert.That(system.BindsToDummy, Is.False);
        Assert.That(system.SpawnKind, Is.EqualTo(SpawnKind.Single));
        Assert.That(system.OriginKind, Is.EqualTo(OriginKind.BoxCenter));
        Assert.That(system.VelocityKind, Is.Null);
        Assert.That(system.MotionKind, Is.EqualTo(MotionKind.None));
    }

    [Test]
    public async Task A_ring_system_reads_its_radius_orbit_path_end_rule_hit_effect_and_looping_keys()
    {
        AddEffect("round", RingSystem);

        var system = (await _library.ReadParticleEffect("round"))!.Systems.Single();

        Assert.That(system.SpawnKind, Is.EqualTo(SpawnKind.OneShot));
        Assert.That(system.OriginKind, Is.EqualTo(OriginKind.Ring));
        Assert.That(system.RingRadius, Is.EqualTo(1.5f));
        Assert.That(system.MotionKind, Is.EqualTo(MotionKind.Orbit));
        Assert.That(system.OrbitSpeed, Is.EqualTo(-Mathf.Pi / 2).Within(1e-5f), "degrees become radians");
        Assert.That(system.PathSpeed, Is.EqualTo(1.5f));
        Assert.That(system.PathPoints, Is.EqualTo(new[] { Vector3.Zero, new Vector3(1, 3, 2) }));
        Assert.That(system.EndKind, Is.EqualTo(EndKind.PathEnd));
        Assert.That(system.HitEffect, Is.EqualTo("spark"));
        Assert.That(system.LifeLoops, Is.True);
    }

    [Test]
    public async Task A_decal_system_reads_into_a_decal_draw_key()
    {
        AddEffect("shadow", DecalSystem);

        var system = (await _library.ReadParticleEffect("shadow"))!.Systems.Single();

        Assert.That(system.DrawKey, Is.EqualTo(new DrawKey(DrawKey.DecalMesh, Texture, BlendClass.Normal,
            Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear)));
        Assert.That(system.DrawKey!.Value.IsDecal, Is.True);
    }

    [Test]
    public async Task An_effect_mesh_and_the_linear_filter_read_into_the_draw_key()
    {
        AddEffect("smoke", MeshSystem.Replace("\"RectPlane\"", $"\"{Mesh}\"").Replace("\"nearest\"", "\"linear\""));

        var drawKey = (await _library.ReadParticleEffect("smoke"))!.Systems.Single().DrawKey!.Value;

        Assert.That(drawKey.Mesh, Is.EqualTo(Mesh));
        Assert.That(drawKey.Filter, Is.EqualTo(BaseMaterial3D.TextureFilterEnum.Linear));
    }

    [Test]
    public async Task A_definition_reads_once_and_stays_cached_until_the_library_clears()
    {
        AddEffect("smoke", MeshSystem);

        var first = await _library.ReadParticleEffect("smoke");

        AddEffect("smoke", MeshSystem, MeshSystem);

        Assert.That(await _library.ReadParticleEffect("smoke"), Is.SameAs(first));

        _library.Clear();

        Assert.That((await _library.ReadParticleEffect("smoke"))!.Systems, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task A_particle_effect_read_after_the_library_clears_reads_its_model_effect_file_again()
    {
        AddEffect("wing", ModelEffectSystem);

        await _library.ReadParticleEffect("wing");

        AddModelEffect("glow", SubEffect, SubEffect);
        _library.Clear();

        var system = (await _library.ReadParticleEffect("wing"))!.Systems.Single();

        Assert.That(system.ModelEffect!.SubEffects, Has.Count.EqualTo(2));
    }

    private static IEnumerable<TestCaseData> BrokenSystems()
    {
        TestCaseData Broken(string system, string name)
        {
            return new TestCaseData(system).SetName(name);
        }

        yield return Broken(MeshSystem.Replace("\"particleCount\": 20", "\"particleCount\": 0"), "No particles");
        yield return Broken(MeshSystem.Replace("\"particleCount\": 20", "\"particleCount\": 101"),
            "More than 100 particles");
        yield return Broken(ModelEffectSystem.Replace("\"particleCount\": 1", "\"particleCount\": 2"),
            "A single spawn of two particles");
        yield return Broken(MeshSystem.Replace("\"delay\": 0.1", "\"delay\": -1"), "A negative delay");
        yield return Broken(MeshSystem.Replace("\"playTime\": 0.7", "\"playTime\": NaN"),
            "A play time that is not a number");
        yield return Broken(MeshSystem.Replace("\"RectPlane\"", "\"Cylinder\""), "A cylinder mesh");
        yield return Broken(MeshSystem.Replace("\"RectPlane\"", "\"models/effect/gone.glb\""),
            "An effect mesh that is not there");
        yield return Broken(MeshSystem.Replace(Texture, "textures/effect/gone.png"), "A texture that is not there");
        yield return Broken(MeshSystem.Replace("\"blend\": \"additive\", ", ""), "A mesh with no blend class");
        yield return Broken(MeshSystem.Replace("\"particleCount\"", "\"endsWithModelEffect\": true, \"particleCount\""),
            "A mesh that ends with a model effect");
        yield return Broken(ModelEffectSystem.Replace("\"particleCount\"",
            $"\"texture\": \"{Texture}\", \"particleCount\""), "A model effect with a texture");
        yield return Broken(ModelEffectSystem.Replace("\"glow\"", "\"gone\""), "A model effect that is not there");
        yield return Broken(MeshSystem.Replace("\"size\": { \"x\": 2,", "\"size\": { \"x\": -2,"),
            "A box with a negative size");
        yield return Broken(MeshSystem.Replace(Box, "\"kind\": \"box\""), "A box with no size");
        yield return Broken(MeshSystem.Replace("\"speed\": 10", "\"speed\": -10"), "A negative speed");
        yield return Broken(MeshSystem.Replace(Ballistic, "\"kind\": \"ballistic\""),
            "Ballistic motion with no acceleration");
        yield return Broken(MeshSystem.Replace(Ballistic, "\"kind\": \"none\""), "A velocity with no motion");
        yield return Broken(MeshSystem.Replace("\"life\": 0.9", "\"life\": 0"), "No life");
        yield return Broken(MeshSystem.Replace("\"rangeDivisor\": 2", "\"rangeDivisor\": 0"), "A range divisor of 0");
        yield return Broken(MeshSystem.Replace(OverLife, "[]"), "No over-life keys");
        yield return Broken(MeshSystem.Replace("\"size\": 0.5", "\"size\": NaN"), "A key size that is not a number");
        yield return Broken(ContinuousSystem.Replace("\"billboard\": false", "\"billboard\": true"),
            "A billboard that aligns to its velocity");
        yield return Broken(ModelEffectSystem.Replace("\"particleCount\"", "\"bindsToDummy\": true, \"particleCount\""),
            "A billboard that binds to the dummy");
        yield return Broken(MeshSystem.Replace("\"billboard\": true", "\"billboard\": false, \"bindsToDummy\": true"),
            "A mesh that binds to the dummy");
        yield return Broken(ModelEffectSystem.Replace("\"particleCount\"", "\"hasModelDirection\": true, \"particleCount\""),
            "A billboard with a model direction");
        yield return Broken(MeshSystem.Replace("\"billboard\": true", "\"billboard\": false, \"hasModelDirection\": true"),
            "A mesh with a model direction");
        yield return Broken(ContinuousSystem.Replace("\"interval\": 0.05", "\"interval\": -0.05"),
            "A negative spawn interval");
        yield return Broken(ContinuousSystem.Replace("\"duration\": 3", "\"duration\": NaN"),
            "A spawn duration that is not a number");
        yield return Broken(ContinuousSystem.Replace("\"kind\": \"boxTop\", \"size\": { \"x\": 2, \"y\": 1, \"z\": 4 }",
            "\"kind\": \"boxTop\""), "A box top with no size");
        yield return Broken(ContinuousSystem.Replace("\"rangeDivisor\": 4", "\"rangeDivisor\": 0"),
            "A velocity range divisor of 0");
        yield return Broken(ContinuousSystem.Replace("\"direction\": { \"x\": 0.5, \"y\": 2, \"z\": 1 },", ""),
            "A random range velocity with no direction");
        yield return Broken(ContinuousSystem.Replace("\"jitter\": { \"x\": 1,", "\"jitter\": { \"x\": NaN,"),
            "A jitter that is not a number");
        yield return Broken(ContinuousSystem.Replace("\"distance\": 0.5", "\"distance\": -0.5"),
            "A negative end distance");
        yield return Broken(RingSystem.Replace("\"radius\": 1.5", "\"radius\": -1"), "A negative ring radius");
        yield return Broken(RingSystem.Replace("\"orbitSpeed\": -90", "\"orbitSpeed\": NaN"),
            "An orbit speed that is not a number");
        yield return Broken(RingSystem.Replace("\"speed\": 1.5", "\"speed\": -1.5"), "A negative path speed");
        yield return Broken(RingSystem.Replace(", { \"x\": 1, \"y\": 3, \"z\": 2 }", ""), "A path of one point");
        yield return Broken(RingSystem.Replace("\"y\": 3,", "\"y\": NaN,"), "A path point that is not a number");
        yield return Broken(RingSystem.Replace(Path + ", ", ""), "A path end with no path");
        yield return Broken(ContinuousSystem.Replace("\"kind\": \"boxTop\", \"size\": { \"x\": 2, \"y\": 1, \"z\": 4 }",
            "\"kind\": \"segment\"").Replace("\"continuous\"", "\"burst\""), "A segment origin with no continuous spawn");
        yield return Broken(DecalSystem.Replace("\"decal\": true,", "\"decal\": true, \"mesh\": \"RectPlane\","),
            "A decal with a mesh");
        yield return Broken(DecalSystem.Replace("\"decal\": true,", "\"decal\": true, \"modelEffect\": \"glow\","),
            "A decal with a model effect");
        yield return Broken(DecalSystem.Replace(Texture, "textures/effect/gone.png"),
            "A decal texture that is not there");
        yield return Broken(DecalSystem.Replace("\"blend\": \"normal\", ", ""), "A decal with no blend class");
        yield return Broken(DecalSystem.Replace("\"blend\": \"normal\", ", "\"blend\": \"screen\", "),
            "A decal with a blend class that a Godot decal does not draw");
    }

    [TestCaseSource(nameof(BrokenSystems))]
    public async Task A_system_with_a_value_that_is_not_valid_is_rejected_and_logged(string broken)
    {
        AddEffect("smoke", MeshSystem, broken);

        var effect = await _library.ReadParticleEffect("smoke");

        Assert.That(effect!.Systems, Has.Count.EqualTo(1));
        Assert.That(_log.Warnings, Has.Some.Contains("effects/particles/smoke.json").And.Contains("system 1"));
    }

    private const string Strip = $$"""
        { "startDummy": 3, "endDummy": 6, "maxSamples": 50, "interval": 0.03, "life": 0.5, "color": "#FF8000FF",
          "texture": "{{Texture}}", "blend": "additive" }
        """;

    private void AddStrips(params string[] strips)
    {
        AddFile("trail", $$"""{ "systems": [], "strips": [ {{string.Join(", ", strips)}} ] }""");
    }

    [Test]
    public async Task A_strip_reads_its_dummies_samples_interval_life_color_and_draw_key()
    {
        AddStrips(Strip);

        var strip = (await _library.ReadParticleEffect("trail"))!.Strips.Single();

        Assert.That(strip, Is.EqualTo(new StripDefinition(
            new DrawKey(DrawKey.StripMesh, Texture, BlendClass.Additive, Billboard: false,
                BaseMaterial3D.TextureFilterEnum.Linear),
            3, 6, 50, 0.03f, 0.5f, Color.Color8(255, 128, 0, 255))));
    }

    [TestCase("\"maxSamples\": 50", "\"maxSamples\": 0", TestName = "No samples")]
    [TestCase("\"interval\": 0.03", "\"interval\": -1", TestName = "A negative interval")]
    [TestCase("\"life\": 0.5", "\"life\": 0", TestName = "No life")]
    [TestCase(Texture, "textures/effect/gone.png", TestName = "A missing texture")]
    public async Task A_strip_with_a_value_that_is_not_valid_is_rejected_and_logged(string value, string broken)
    {
        AddStrips(Strip, Strip.Replace(value, broken));

        var effect = await _library.ReadParticleEffect("trail");

        Assert.That(effect!.Strips, Has.Count.EqualTo(1));
        Assert.That(_log.Warnings, Has.Some.Contains("effects/particles/trail.json").And.Contains("strip 1"));
    }

    [Test]
    public async Task A_particle_effect_with_no_strips_field_has_no_strips()
    {
        AddEffect("smoke", MeshSystem);

        Assert.That((await _library.ReadParticleEffect("smoke"))!.Strips, Is.Empty);
    }

    [TestCase("{ \"systems\": [", TestName = "Text that is not a particle effect")]
    [TestCase("{ }", TestName = "No systems")]
    [TestCase($$"""{ "systems": [ {{MeshSystem}} ] }""", TestName = "A module kind that is not known")]
    public async Task A_file_that_is_not_a_particle_effect_reads_as_none_and_is_logged(string text)
    {
        AddFile("smoke", text.Replace("\"burst\"", "\"fountain\""));

        Assert.That(await _library.ReadParticleEffect("smoke"), Is.Null);
        Assert.That(_log.Warnings, Has.Some.Contains("effects/particles/smoke.json"));
    }

    [Test]
    public async Task A_missing_particle_effect_reads_as_none_and_is_logged()
    {
        Assert.That(await _library.ReadParticleEffect("gone"), Is.Null);
        Assert.That(_log.Warnings, Has.Some.Contains("gone"));
    }

    [Test]
    public void The_library_lists_the_particle_effect_names()
    {
        AddEffect("smoke", MeshSystem);
        AddEffect("fire", MeshSystem);

        Assert.That(_library.ListParticleEffects(), Is.EqualTo(new[] { "fire", "smoke" }));
    }
}
