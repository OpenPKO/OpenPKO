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

public class EffectLibraryTests
{
    private const string Texture = "textures/effect/glow.png";

    private const string Mesh = "models/effect/dirk.glb";

    private MemoryContentSource _content;

    private EffectLibrary _library;

    private CaptureLog _log;

    [SetUp]
    public void CreateLibrary()
    {
        _content = new MemoryContentSource();
        _content.Add(Texture, [1]);
        _content.Add(Mesh, [1]);
        _library = new EffectLibrary(_content);
        _log = new CaptureLog();
    }

    [TearDown]
    public void RestoreLog()
    {
        _log.Dispose();
    }

    private static string SubEffect(string mesh = "\"RectPlane\"", string texture = $"\"{Texture}\"",
        string time = "0.5", string scale = "{ \"x\": 1, \"y\": 2, \"z\": 3 }", string keyframes = null,
        string uv = "\"uvSource\": \"mesh\"", string extra = "")
    {
        keyframes ??= $$"""
            [ { "time": {{time}}, "scale": {{scale}}, "angle": { "x": 90, "y": 0, "z": -45 },
                "position": { "x": 4, "y": 5, "z": 6 }, "color": "#FF800040" } ]
            """;

        return $$"""
            { "mesh": {{mesh}}, "texture": {{texture}}, "blend": "additive", "alpha": true, "billboard": false,
              "rotateToBoard": true, {{uv}}{{extra}}, "keyframes": {{keyframes}} }
            """;
    }

    private void AddEffect(string name, params string[] subEffects)
    {
        AddFile(name, $$"""{ "subEffects": [ {{string.Join(", ", subEffects)}} ] }""");
    }

    private void AddFile(string name, string text)
    {
        _content.Add($"effects/models/{name}.json", Encoding.UTF8.GetBytes(text));
    }

    [Test]
    public async Task A_model_effect_reads_from_its_file_in_the_model_effect_folder()
    {
        AddEffect("glow", SubEffect());

        var effect = await _library.ReadModelEffect("glow");
        var subEffect = effect!.SubEffects.Single();
        var key = subEffect.Sample(0f);

        Assert.That(subEffect.DrawKeys.Single(), Is.EqualTo(new DrawKey(BuiltInMesh.RectPlane, Texture, BlendClass.Additive,
            Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear)));
        Assert.That(subEffect.Length, Is.EqualTo(0.5f));
        Assert.That(key.Scale, Is.EqualTo(new Vector3(1, 2, 3)));
        Assert.That(key.Angle.DistanceTo(new Vector3(Mathf.Pi / 2, 0, -Mathf.Pi / 4)), Is.LessThan(1e-5f));
        Assert.That(key.Position, Is.EqualTo(new Vector3(4, 5, 6)));
        Assert.That(key.Color, Is.EqualTo(Color.Color8(255, 128, 0, 64)));
    }

    [Test]
    public async Task A_definition_reads_once_and_stays_cached()
    {
        AddEffect("glow", SubEffect());

        var first = await _library.ReadModelEffect("glow");

        AddEffect("glow", SubEffect(), SubEffect());

        Assert.That(await _library.ReadModelEffect("glow"), Is.SameAs(first));
    }

    [Test]
    public async Task A_definition_reads_the_file_again_after_the_library_clears()
    {
        AddEffect("glow", SubEffect());

        await _library.ReadModelEffect("glow");

        AddEffect("glow", SubEffect(), SubEffect());
        _library.Clear();

        Assert.That((await _library.ReadModelEffect("glow"))!.SubEffects, Has.Count.EqualTo(2));
    }

    [TestCase("\"Sphere\"", null, null, null, null, TestName = "A mesh the client does not make")]
    [TestCase(null, "\"textures/effect/gone.png\"", null, null, null, TestName = "A texture that is not there")]
    [TestCase(null, "\"../glow.png\"", null, null, null, TestName = "A texture path out of the content")]
    [TestCase(null, null, "-1", null, null, TestName = "A negative key time")]
    [TestCase(null, null, null, "{ \"x\": NaN, \"y\": 1, \"z\": 1 }", null, TestName = "A scale that is not a number")]
    [TestCase(null, null, null, null, "[]", TestName = "No keyframes")]
    public async Task A_sub_effect_with_a_value_that_is_not_valid_is_rejected_and_logged(string mesh,
        string texture, string time, string scale, string keyframes)
    {
        var broken = SubEffect(mesh ?? "\"RectPlane\"", texture ?? $"\"{Texture}\"", time ?? "0.5",
            scale ?? "{ \"x\": 1, \"y\": 1, \"z\": 1 }", keyframes);

        AddEffect("glow", SubEffect(), broken);

        var effect = await _library.ReadModelEffect("glow");

        Assert.That(effect!.SubEffects, Has.Count.EqualTo(1));
        Assert.That(_log.Warnings, Has.Some.Contains("effects/models/glow.json").And.Contains("sub-effect 1"));
    }

    private const string Smoke = "textures/effect/smoke.png";

    private static string Cylinder(string segments = "8", string shape = ShapeJson, string extra = "")
    {
        return $$"""
            { "mesh": "Cylinder", "segments": {{segments}}, "texture": "{{Texture}}", "blend": "additive",
              "alpha": true, "billboard": false, "rotateToBoard": true, "uvSource": "mesh"{{extra}},
              "keyframes": [ { "time": 1, "scale": { "x": 1, "y": 1, "z": 1 }, "angle": { "x": 0, "y": 0, "z": 0 },
                "position": { "x": 0, "y": 0, "z": 0 }, "color": "#FFFFFFFF"{{shape}} } ] }
            """;
    }

    private const string ShapeJson = """, "shape": { "topRadius": 2, "bottomRadius": 1, "height": 3 }""";

    private const string TwoRects = """
        { "frameTime": 0.5, "rects": [ { "position": { "x": 0, "y": 0 }, "size": { "x": 0.5, "y": 1 } },
          { "position": { "x": 0.5, "y": 0 }, "size": { "x": 0.5, "y": 1 } } ] }
        """;

    private async Task<SubEffectDefinition> ReadOnlySubEffect(string subEffect)
    {
        AddEffect("glow", subEffect);

        return (await _library.ReadModelEffect("glow"))!.SubEffects.Single();
    }

    [Test]
    public async Task Atlas_frames_read_as_uv_rects_with_their_frame_time()
    {
        var subEffect = await ReadOnlySubEffect(SubEffect(uv: $$"""
            "uvSource": "atlasFrames", "uvFrames": {{TwoRects}}
            """));

        Assert.That(subEffect.UvSource, Is.EqualTo(UvSource.AtlasFrames));
        Assert.That(subEffect.UvFrameTime, Is.EqualTo(0.5f));
        Assert.That(subEffect.UvRects, Is.EqualTo(new[] { new Rect2(0, 0, 0.5f, 1), new Rect2(0.5f, 0, 0.5f, 1) }));
    }

    [Test]
    public async Task Texture_frames_read_as_one_draw_key_for_each_texture()
    {
        _content.Add(Smoke, [1]);

        var subEffect = await ReadOnlySubEffect(SubEffect(texture: "null", extra: $$"""
            , "textureFrames": { "frameTime": 0.2, "textures": [ "{{Texture}}", "{{Smoke}}" ] }
            """));

        Assert.That(subEffect.DrawKeys.Select(key => key.Texture), Is.EqualTo(new[] { Texture, Smoke }));
        Assert.That(subEffect.TextureFrameTime, Is.EqualTo(0.2f));
    }

    [Test]
    public async Task A_rotation_loop_reads_as_a_unit_axis_and_radians_per_second()
    {
        var subEffect = await ReadOnlySubEffect(SubEffect(extra: """
            , "rotationLoop": { "axis": { "x": 0, "y": 2, "z": 0 }, "speed": 90 }
            """));

        Assert.That(subEffect.RotationLoop!.Value.Axis, Is.EqualTo(Vector3.Up));
        Assert.That(subEffect.RotationLoop!.Value.Speed, Is.EqualTo(Mathf.Pi / 2).Within(1e-5f));
    }

    [Test]
    public async Task The_whole_effect_rotation_reads_with_the_effect()
    {
        AddFile("glow", $$"""
            { "rotation": { "axis": { "x": 0, "y": 1, "z": 0 }, "speed": -180 }, "subEffects": [ {{SubEffect()}} ] }
            """);

        var effect = await _library.ReadModelEffect("glow");

        Assert.That(effect!.Rotation!.Value.Speed, Is.EqualTo(-Mathf.Pi).Within(1e-5f));
    }

    [Test]
    public async Task A_whole_effect_rotation_with_no_axis_rejects_the_file()
    {
        AddFile("glow", $$"""
            { "rotation": { "axis": { "x": 0, "y": 0, "z": 0 }, "speed": 90 }, "subEffects": [ {{SubEffect()}} ] }
            """);

        Assert.That(await _library.ReadModelEffect("glow"), Is.Null);
        Assert.That(_log.Warnings, Has.Some.Contains("whole-effect rotation"));
    }

    [Test]
    public async Task Rotate_to_board_off_reads_with_the_sub_effect()
    {
        var subEffect = await ReadOnlySubEffect(SubEffect().Replace("\"rotateToBoard\": true",
            "\"rotateToBoard\": false"));

        Assert.That(subEffect.RotatesToBoard, Is.False);
    }

    [Test]
    public async Task Alpha_off_reads_into_the_draw_key()
    {
        var subEffect = await ReadOnlySubEffect(SubEffect().Replace("\"alpha\": true", "\"alpha\": false"));

        Assert.That(subEffect.DrawKeys.Single().Alpha, Is.False);
    }

    [Test]
    public async Task An_effect_mesh_reads_into_the_draw_key()
    {
        var subEffect = await ReadOnlySubEffect(SubEffect(mesh: $"\"{Mesh}\""));

        Assert.That(subEffect.DrawKeys.Single().Mesh, Is.EqualTo(Mesh));
        Assert.That(subEffect.DrawKeys.Single().IsBuiltInMesh, Is.False);
    }

    [Test]
    public async Task A_cylinder_reads_its_segments_and_the_shape_of_each_key()
    {
        var subEffect = await ReadOnlySubEffect(Cylinder());

        Assert.That(subEffect.DrawKeys.Single().Segments, Is.EqualTo(8));
        Assert.That(subEffect.Sample(0).Custom, Is.EqualTo(new Vector4(2, 1, 3, 0)));
    }

    private static IEnumerable<TestCaseData> BrokenSubEffects()
    {
        TestCaseData Broken(string subEffect, string name)
        {
            return new TestCaseData(subEffect).SetName(name);
        }

        yield return Broken(Cylinder(segments: "0"), "A cylinder with no segments");
        yield return Broken(Cylinder(segments: "null"), "A cylinder with no segment count");
        yield return Broken(Cylinder(shape: ""), "A cylinder key with no shape");
        yield return Broken(Cylinder(shape: ShapeJson.Replace("\"height\": 3", "\"height\": NaN")),
            "A cylinder shape that is not a number");
        yield return Broken(Cylinder().Replace("\"billboard\": false", "\"billboard\": true"), "A billboard cylinder");
        yield return Broken(Cylinder().Replace("\"uvSource\": \"mesh\"", $$"""
            "uvSource": "atlasFrames", "uvFrames": {{TwoRects}}
            """), "Atlas frames on a cylinder");
        yield return Broken(SubEffect(mesh: "\"models/effect/gone.glb\""), "An effect mesh that is not there");
        yield return Broken(SubEffect(mesh: $"\"{Mesh}\"").Replace("\"billboard\": false", "\"billboard\": true"),
            "A billboard effect mesh");
        yield return Broken(SubEffect(mesh: $"\"{Mesh}\"", uv: $$"""
            "uvSource": "atlasFrames", "uvFrames": {{TwoRects}}
            """), "Atlas frames on an effect mesh");
        yield return Broken(SubEffect(uv: """ "uvSource": "atlasFrames" """), "Atlas frames with no rect");
        yield return Broken(SubEffect(uv: $$"""
            "uvSource": "uvScroll", "uvFrames": {{TwoRects.Replace("\"frameTime\": 0.5", "\"frameTime\": 0")}}
            """), "UV frames with no frame time");
        yield return Broken(SubEffect(extra: $$"""
            , "textureFrames": { "frameTime": 0.2, "textures": [ "{{Texture}}" ] }
            """), "A texture and texture frames");
        yield return Broken(SubEffect(texture: "null", extra: """
            , "textureFrames": { "frameTime": 0.2, "textures": [ "textures/effect/gone.png" ] }
            """), "A texture frame that is not there");
        yield return Broken(SubEffect(texture: "null", extra: """
            , "textureFrames": { "frameTime": 0.2, "textures": [] }
            """), "Texture frames with no texture");
        yield return Broken(SubEffect(extra: """
            , "rotationLoop": { "axis": { "x": 0, "y": 0, "z": 0 }, "speed": 90 }
            """), "A rotation loop with no axis");
    }

    [TestCaseSource(nameof(BrokenSubEffects))]
    public async Task A_sub_effect_with_a_part_that_is_not_valid_is_rejected_and_logged(string broken)
    {
        AddEffect("glow", SubEffect(), broken);

        var effect = await _library.ReadModelEffect("glow");

        Assert.That(effect!.SubEffects, Has.Count.EqualTo(1));
        Assert.That(_log.Warnings, Has.Some.Contains("effects/models/glow.json").And.Contains("sub-effect 1"));
    }

    [TestCase("{ \"subEffects\": [", TestName = "Text that is not JSON")]
    [TestCase("{ }", TestName = "No sub-effects")]
    [TestCase("null", TestName = "A null document")]
    public async Task A_file_that_is_not_a_model_effect_reads_as_none_and_is_logged(string text)
    {
        AddFile("glow", text);

        Assert.That(await _library.ReadModelEffect("glow"), Is.Null);
        Assert.That(_log.Warnings, Has.Some.Contains("effects/models/glow.json"));
    }

    [Test]
    public async Task A_blend_class_that_is_not_known_rejects_the_file()
    {
        AddEffect("glow", SubEffect().Replace("\"additive\"", "\"glowing\""));

        Assert.That(await _library.ReadModelEffect("glow"), Is.Null);
    }

    [Test]
    public async Task A_missing_model_effect_reads_as_none_and_is_logged()
    {
        Assert.That(await _library.ReadModelEffect("gone"), Is.Null);
        Assert.That(_log.Warnings, Has.Some.Contains("gone"));
    }

    [Test]
    public void The_library_lists_the_model_effect_names()
    {
        AddEffect("smoke", SubEffect());
        AddEffect("glow", SubEffect());

        Assert.That(_library.ListModelEffects(), Is.EqualTo(new[] { "glow", "smoke" }));
    }
}
