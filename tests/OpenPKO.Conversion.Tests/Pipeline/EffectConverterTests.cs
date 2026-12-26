using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Conversion.Gltf;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Effects;
using OpenPKO.Legacy.MindPower.Geometry;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class EffectConverterTests
    {
        private const string Texture = "fire.tga";

        private static readonly Vector2[] DefaultUv = [new(0, 1), new(0, 0), new(1, 0), new(1, 1)];

        private record UvRectValue(float X, float Y, float Width, float Height);

        private record ShapeValue(float TopRadius, float BottomRadius, float Height);

        private FakeClient _client;
        private CaptureLog _log;

        [SetUp]
        public void SetUp()
        {
            _client = new FakeClient();
            _log = new CaptureLog();
            _client.AddTexture("effect", "tga/03040032.tga", Texture);
        }

        [TearDown]
        public void TearDown()
        {
            _log.Dispose();
            _client.Dispose();
        }

        private static Effect SubEffect()
        {
            return new Effect
            {
                Name = "part",
                EffectType = EffectType.Model,
                SourceBlend = (int)D3DBlend.SrcAlpha,
                DestinationBlend = (int)D3DBlend.InvSrcAlpha,
                Length = 1,
                FrameTime = [1f],
                FrameSize = [Vector3.One],
                FrameAngle = [Vector3.Zero],
                FramePosition = [Vector3.Zero],
                FrameColor = [new RgbaF(1, 1, 1, 1)],
                TextureCoordinateVertexCount = 4,
                TextureCoordinateLists = [DefaultUv],
                TextureName = Texture,
                TextureLists = [DefaultUv],
                ModelName = "RectPlane",
                VertexShaderIndex = 1,
                TextureFrameNames = [],
                Alpha = 1,
                RotationBoard = 1,
            };
        }

        private void AddEffect(string fileName, uint version = 7, params Effect[] subEffects)
        {
            AddEffect(fileName, new EffFile
            {
                Version = version,
                PathName = string.Empty,
                SoundName = string.Empty,
                RotationAxis = Vector3.UnitZ,
                RotationVelocity = 1,
                Effects = subEffects,
            });
        }

        private void AddEffect(string fileName, EffFile file)
        {
            var path = Path.Combine(_client.ClientRoot, "effect", fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(path));

            using var stream = File.Create(path);

            file.Write(stream);
        }

        private UnitResult[] Convert()
        {
            return new ConversionPipeline(_client.Settings()).ConvertAll(ContentKind.Effect)
                .Where(result => !EffectConverter.SystemTextures.Contains(result.Name))
                .ToArray();
        }

        private string ConvertedPath(string name)
        {
            return Path.Combine(_client.OutputRoot, "effects", "models", name + ".json");
        }

        private JArray ReadSubEffects(string name)
        {
            return (JArray)JObject.Parse(File.ReadAllText(ConvertedPath(name)))["subEffects"];
        }

        private JObject ConvertOne(Effect subEffect, uint version = 7)
        {
            AddEffect("one.eff", version, subEffect);

            Convert();

            return (JObject)ReadSubEffects("one").Single();
        }

        [Test]
        public void A_system_texture_converts_with_no_effect_that_names_it()
        {
            _client.AddTexture("effect", "tga/03040032.tga", "sel1.tga");

            var result = new ConversionPipeline(_client.Settings()).ConvertAll(ContentKind.Effect)
                .Single(unit => unit.Name == "sel1.tga");

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(File.Exists(_client.ConvertedTexture("effect", "sel1.png")), Is.True);
        }

        [Test]
        public void Each_eff_file_becomes_one_model_effect_file_under_its_lowercase_name()
        {
            AddEffect("Glow.eff", subEffects: SubEffect());
            AddEffect("speed up.eff", subEffects: SubEffect());

            var results = Convert();

            Assert.That(results.Select(result => result.Outcome), Is.All.EqualTo(ConversionOutcome.Converted));
            Assert.That(File.Exists(ConvertedPath("glow")), Is.True);
            Assert.That(File.Exists(ConvertedPath("speed up")), Is.True);
        }

        [Test]
        public void A_sub_effect_holds_its_mesh_texture_blend_class_and_flags()
        {
            var source = SubEffect();
            source.ModelName = "Rect";
            source.TextureName = "Fire.TGA";
            source.SourceBlend = (int)D3DBlend.SrcAlpha;
            source.DestinationBlend = (int)D3DBlend.One;
            source.Alpha = 0;
            source.Billboard = 1;

            var subEffect = ConvertOne(source);

            Assert.That((string)subEffect["mesh"], Is.EqualTo("Rect"));
            Assert.That((string)subEffect["texture"], Is.EqualTo("textures/effect/fire.png"));
            Assert.That((string)subEffect["blend"], Is.EqualTo("additive"));
            Assert.That((bool)subEffect["alpha"], Is.False);
            Assert.That((bool)subEffect["billboard"], Is.True);
        }

        [Test]
        public void A_keyframe_is_in_client_axes_metres_seconds_and_degrees()
        {
            var source = SubEffect();
            source.FrameTime = [0.5f];
            source.FrameSize = [new Vector3(1, 2, 3)];
            source.FrameAngle = [new Vector3(MathF.PI / 2, MathF.PI / 4, MathF.PI / 6)];
            source.FramePosition = [new Vector3(4, 5, 6)];
            source.FrameColor = [new RgbaF(1, 0.5f, 0, 0.25f)];

            var keyframe = ConvertOne(source)["keyframes"]!.Single();

            Assert.That((float)keyframe["time"], Is.EqualTo(0.5f));
            Assert.That(Read(keyframe["scale"]), Is.EqualTo(new Vector3(1, 3, 2)));
            Assert.That(Vector3.Distance(Read(keyframe["angle"]), new Vector3(-90, -30, -45)), Is.LessThan(1e-3f),
                "pitch, roll and yaw become the client X, Y and Z angles, in the other direction");
            Assert.That(Read(keyframe["position"]), Is.EqualTo(new Vector3(4, 6, 5)));
            Assert.That((string)keyframe["color"], Is.EqualTo("#FF800040"));
        }

        [Test]
        public void The_keyframes_keep_their_order()
        {
            var source = SubEffect();
            source.FrameTime = [0.1f, 0.2f, 0.3f];
            source.FrameSize = [Vector3.One, Vector3.One, Vector3.One];
            source.FrameAngle = [Vector3.Zero, Vector3.Zero, Vector3.Zero];
            source.FramePosition = [Vector3.Zero, Vector3.UnitX, Vector3.Zero];
            source.FrameColor = [new RgbaF(1, 1, 1, 0), new RgbaF(1, 1, 1, 1), new RgbaF(1, 1, 1, 0)];

            var keyframes = ConvertOne(source)["keyframes"]!;

            Assert.That(keyframes.Select(keyframe => (float)keyframe["time"]), Is.EqualTo(new[] { 0.1f, 0.2f, 0.3f }));
            Assert.That(Read(keyframes[1]!["position"]), Is.EqualTo(Vector3.UnitX));
        }

        [Test]
        public void Alpha_is_on_in_files_older_than_version_6()
        {
            var source = SubEffect();
            source.Alpha = 0;

            Assert.That((bool)ConvertOne(source, version: 5)["alpha"], Is.True);
        }

        [Test]
        public void An_effect_texture_converts_to_png_in_the_effect_texture_folder()
        {
            ConvertOne(SubEffect());

            Assert.That(File.Exists(_client.ConvertedTexture("effect", "fire.png")), Is.True);
        }

        [Test]
        public void A_sub_effect_with_a_missing_texture_is_skipped_and_logged()
        {
            var missing = SubEffect();
            missing.TextureName = "gone.tga";

            AddEffect("one.eff", subEffects: [missing, SubEffect()]);

            Convert();

            Assert.That(ReadSubEffects("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("gone"));
        }

        private static IEnumerable<TestCaseData> BlendPairs()
        {
            TestCaseData Pair(D3DBlend source, D3DBlend destination, string blend, bool isExact)
            {
                return new TestCaseData(source, destination, blend, isExact)
                    .SetName($"The pair {source}/{destination} is {blend}{(isExact ? string.Empty : ", logged")}");
            }

            yield return Pair(D3DBlend.SrcAlpha, D3DBlend.InvSrcAlpha, "normal", true);
            yield return Pair(D3DBlend.SrcAlpha, D3DBlend.One, "additive", true);
            yield return Pair(D3DBlend.SrcAlpha, D3DBlend.DestAlpha, "additive", true);
            yield return Pair(D3DBlend.SrcColor, D3DBlend.One, "additiveColor", true);
            yield return Pair(D3DBlend.SrcColor, D3DBlend.DestAlpha, "additiveColor", true);
            yield return Pair(D3DBlend.InvSrcAlpha, D3DBlend.DestAlpha, "additiveInverse", true);
            yield return Pair(D3DBlend.InvSrcAlpha, D3DBlend.One, "additiveInverse", true);
            yield return Pair(D3DBlend.DestAlpha, D3DBlend.InvSrcAlpha, "premultiplied", true);
            yield return Pair(D3DBlend.DestAlpha, D3DBlend.InvSrcColor, "screen", true);
            yield return Pair(D3DBlend.InvDestColor, D3DBlend.One, "screen", true);
            yield return Pair(D3DBlend.InvDestColor, D3DBlend.DestAlpha, "screen", true);
            yield return Pair(D3DBlend.One, D3DBlend.One, "additive", false);
            yield return Pair(D3DBlend.One, D3DBlend.DestAlpha, "additive", false);
            yield return Pair(D3DBlend.DestAlpha, D3DBlend.DestAlpha, "additive", false);
            yield return Pair(D3DBlend.SrcColor, D3DBlend.InvSrcColor, "screen", false);
            yield return Pair(D3DBlend.SrcAlpha, D3DBlend.InvSrcColor, "screen", false);
            yield return Pair(D3DBlend.SrcColor, D3DBlend.InvSrcAlpha, "premultiplied", false);
            yield return Pair(D3DBlend.SrcAlpha, D3DBlend.Zero, "normal", false);
            yield return Pair(D3DBlend.InvSrcColor, D3DBlend.InvSrcAlpha, "normal", false);
        }

        [TestCaseSource(nameof(BlendPairs))]
        public void Each_blend_pair_in_the_data_has_a_blend_class(D3DBlend source, D3DBlend destination,
            string blend, bool isExact)
        {
            var subEffect = SubEffect();
            subEffect.SourceBlend = (int)source;
            subEffect.DestinationBlend = (int)destination;

            Assert.That((string)ConvertOne(subEffect)["blend"], Is.EqualTo(blend));
            Assert.That(_log.Warnings.Any(warning => warning.Contains($"{source}/{destination}")),
                Is.EqualTo(!isExact));
        }

        [Test]
        public void A_sub_effect_with_a_blend_pair_that_has_no_class_is_skipped_and_logged()
        {
            var subEffect = SubEffect();
            subEffect.SourceBlend = (int)D3DBlend.Zero;
            subEffect.DestinationBlend = (int)D3DBlend.Zero;

            AddEffect("one.eff", subEffects: subEffect);

            Convert();

            Assert.That(ReadSubEffects("one"), Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("Zero/Zero"));
        }

        [Test]
        public void A_sub_effect_with_an_effect_mesh_names_the_mesh_converted_to_the_effect_model_folder()
        {
            _client.AddModel("effect", "lgo/dirk.lgo", "Dirk.lgo");

            var subEffect = SubEffect();
            subEffect.ModelName = "dirk.lgo";

            Assert.That((string)ConvertOne(subEffect)["mesh"], Is.EqualTo("models/effect/dirk.glb"));
            Assert.That(File.Exists(Path.Combine(_client.OutputRoot, "models", "effect", "dirk.glb")), Is.True);
        }

        [Test]
        public void An_effect_mesh_that_no_effect_names_also_converts()
        {
            _client.AddModel("effect", "lgo/dirk.lgo");

            var results = Convert();

            Assert.That(results.Single().Artifacts.Single().ModelPath,
                Is.EqualTo(Path.Combine(_client.OutputRoot, "models", "effect", "dirk.glb")));
        }

        [Test]
        public void A_sub_effect_with_a_missing_effect_mesh_is_skipped_and_logged()
        {
            var subEffect = SubEffect();
            subEffect.ModelName = "01020018.lgo";

            AddEffect("one.eff", subEffects: [subEffect, SubEffect()]);

            Convert();

            Assert.That(ReadSubEffects("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("01020018.lgo").And.Contains("missing"));
        }

        [Test]
        public void A_skinned_effect_mesh_does_not_bind_to_the_skeleton_of_its_name()
        {
            _client.AddModel("effect", "lgo/0724000000.lgo");
            _client.AddSkeleton("lab/0724.lab");

            var artifact = Convert().Single().Artifacts.Single();

            using var stream = File.OpenRead(artifact.ModelPath);

            Assert.That(GltfReader.Read(stream).Document.Skins, Is.Null.Or.Empty);
        }

        [Test]
        public void Atlas_frames_on_an_effect_mesh_take_the_mesh_uv_and_are_logged()
        {
            _client.AddModel("effect", "lgo/dirk.lgo");

            var subEffect = SubEffect();
            subEffect.ModelName = "dirk.lgo";
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.VertexShaderIndex = 0;
            subEffect.TextureLists = [DefaultUv, DefaultUv];

            Assert.That((string)ConvertOne(subEffect)["uvSource"], Is.EqualTo("mesh"));
            Assert.That(_log.Warnings, Has.Some.Contains("atlas frames on dirk.lgo"));
        }

        [TestCase("Triangle")]
        [TestCase("TrianglePlane")]
        [TestCase("Rect")]
        [TestCase("RectZ")]
        [TestCase("RectPlane")]
        public void Each_flat_built_in_mesh_converts_by_its_name(string mesh)
        {
            var subEffect = SubEffect();
            subEffect.ModelName = mesh;

            Assert.That((string)ConvertOne(subEffect)["mesh"], Is.EqualTo(mesh));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(3)]
        public void Atlas_frames_step_through_rects_of_the_texture(int vertexShaderIndex)
        {
            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.VertexShaderIndex = vertexShaderIndex;
            subEffect.TextureFrameTime = 0.25f;
            subEffect.TextureLists =
            [
                [new(0, 0.5f), new(0, 0), new(0.25f, 0), new(0.25f, 0.5f)],
                [new(0.25f, 1), new(0.25f, 0.5f), new(0.5f, 0.5f), new(0.5f, 1)],
            ];

            var converted = ConvertOne(subEffect);
            var rects = converted["uvFrames"]!["rects"]!;

            Assert.That((string)converted["uvSource"], Is.EqualTo("atlasFrames"));
            Assert.That((float)converted["uvFrames"]!["frameTime"], Is.EqualTo(0.25f));
            Assert.That(rects.Select(ReadRect), Is.EqualTo(new[]
            {
                new UvRectValue(0, 0, 0.25f, 0.5f),
                new UvRectValue(0.25f, 0.5f, 0.25f, 0.5f),
            }));
        }

        [Test]
        public void Uv_scroll_blends_between_rects_of_its_uv_sets()
        {
            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.ModelUv;
            subEffect.VertexShaderIndex = 0;
            subEffect.TextureCoordinateFrameTime = 4;
            subEffect.TextureCoordinateLists =
            [
                [new(0, 0.1f), new(0, 0), new(1, 0), new(1, 0.1f)],
                [new(0, 1.2f), new(0, 0), new(1, 0), new(1, 1.2f)],
            ];

            var converted = ConvertOne(subEffect);

            Assert.That((string)converted["uvSource"], Is.EqualTo("uvScroll"));
            Assert.That((float)converted["uvFrames"]!["frameTime"], Is.EqualTo(4));
            Assert.That(converted["uvFrames"]!["rects"]!.Select(ReadRect), Is.EqualTo(new[]
            {
                new UvRectValue(0, 0, 1, 0.1f),
                new UvRectValue(0, 0, 1, 1.2f),
            }));
        }

        [Test]
        public void A_triangle_uv_set_converts_to_a_rect_of_the_triangle_uv()
        {
            var subEffect = SubEffect();
            subEffect.ModelName = "Triangle";
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.VertexShaderIndex = 0;
            subEffect.TextureCoordinateVertexCount = 3;
            subEffect.TextureCoordinateLists = [[new(0, 1), new(0.5f, 0), new(1, 1)]];
            subEffect.TextureLists =
            [
                [new(0, 1), new(0.25f, 0.5f), new(0.5f, 1)],
                [new(0.5f, 1), new(0.75f, 0.5f), new(1, 1)],
            ];

            var rects = ConvertOne(subEffect)["uvFrames"]!["rects"]!;

            Assert.That(rects.Select(ReadRect), Is.EqualTo(new[]
            {
                new UvRectValue(0, 0.5f, 0.5f, 0.5f),
                new UvRectValue(0.5f, 0.5f, 0.5f, 0.5f),
            }));
        }

        [Test]
        public void The_mesh_uv_shader_takes_the_mesh_uv_whatever_uv_sets_the_file_holds()
        {
            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.TextureLists = [DefaultUv, DefaultUv.Reverse().ToArray()];

            var converted = ConvertOne(subEffect);

            Assert.That((string)converted["uvSource"], Is.EqualTo("mesh"));
            Assert.That(converted["uvFrames"], Is.Null);
        }

        [Test]
        public void One_default_uv_set_is_no_atlas()
        {
            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.VertexShaderIndex = 0;

            var converted = ConvertOne(subEffect);

            Assert.That((string)converted["uvSource"], Is.EqualTo("mesh"));
            Assert.That(_log.Warnings, Is.Empty);
        }

        [Test]
        public void A_uv_set_that_is_not_a_rect_is_skipped_and_logged()
        {
            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.VertexShaderIndex = 0;
            subEffect.TextureLists = [DefaultUv, [new(0, 1), new(0, 0), new(1, 0.5f), new(1, 1)]];

            AddEffect("one.eff", subEffects: subEffect);

            Convert();

            Assert.That(ReadSubEffects("one"), Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("UV set 1").And.Contains("not a rect"));
        }

        [Test]
        public void A_vertex_shader_index_with_no_uv_source_is_skipped_and_logged()
        {
            var subEffect = SubEffect();
            subEffect.VertexShaderIndex = 4;

            AddEffect("one.eff", subEffects: subEffect);

            Convert();

            Assert.That(ReadSubEffects("one"), Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("vertex shader index 4"));
        }

        [Test]
        public void Texture_frames_hold_each_texture_and_the_second_frame_time()
        {
            _client.AddTexture("effect", "tga/03040032.tga", "smoke.tga");

            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.FrameTex;
            subEffect.VertexShaderIndex = 0;
            subEffect.TextureName = string.Empty;
            subEffect.TextureFrameNames = ["fire", "smoke"];
            subEffect.TextureFrameTimeA = 0.1f;
            subEffect.TextureFrameTimeB = 0.17f;

            var converted = ConvertOne(subEffect);

            Assert.That(converted["texture"], Is.Null);
            Assert.That((string)converted["uvSource"], Is.EqualTo("mesh"));
            Assert.That((float)converted["textureFrames"]!["frameTime"], Is.EqualTo(0.17f));
            Assert.That(converted["textureFrames"]!["textures"]!.Select(texture => (string)texture),
                Is.EqualTo(new[] { "textures/effect/fire.png", "textures/effect/smoke.png" }));
        }

        [Test]
        public void A_sub_effect_with_a_missing_texture_frame_is_skipped_and_logged()
        {
            var subEffect = SubEffect();
            subEffect.EffectType = EffectType.FrameTex;
            subEffect.TextureName = string.Empty;
            subEffect.TextureFrameNames = ["fire", "gone"];

            AddEffect("one.eff", subEffects: subEffect);

            Convert();

            Assert.That(ReadSubEffects("one"), Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("gone"));
        }

        private static Effect Shape(string mesh)
        {
            var subEffect = SubEffect();
            subEffect.ModelName = mesh;
            subEffect.FrameTime = [0.5f, 0.5f];
            subEffect.FrameSize = [Vector3.One, Vector3.One];
            subEffect.FrameAngle = [Vector3.Zero, Vector3.Zero];
            subEffect.FramePosition = [Vector3.Zero, Vector3.Zero];
            subEffect.FrameColor = [new RgbaF(1, 1, 1, 1), new RgbaF(1, 1, 1, 1)];
            subEffect.SegmentCount = 16;
            subEffect.Height = 3;
            subEffect.TopRadius = 2;
            subEffect.BottomRadius = 1;

            return subEffect;
        }

        [Test]
        public void A_cylinder_holds_its_segments_and_the_file_shape_at_each_keyframe()
        {
            var converted = ConvertOne(Shape("Cylinder"));

            Assert.That((int)converted["segments"], Is.EqualTo(16));
            Assert.That(converted["keyframes"]!.Select(keyframe => ReadShape(keyframe["shape"])),
                Is.All.EqualTo(new ShapeValue(2, 1, 3)));
        }

        [Test]
        public void A_cylinder_with_shape_parameters_holds_the_shape_of_each_keyframe()
        {
            var subEffect = Shape("Cylinder");
            subEffect.UseParameter = 1;
            subEffect.CylinderParameters =
            [
                new EffectCylinderParameters { Segments = 8, Height = 1, TopRadius = 0.5f, BottomRadius = 0.25f },
                new EffectCylinderParameters { Segments = 8, Height = 4, TopRadius = 2, BottomRadius = 3 },
            ];

            var converted = ConvertOne(subEffect);

            Assert.That((int)converted["segments"], Is.EqualTo(8));
            Assert.That(converted["keyframes"]!.Select(keyframe => ReadShape(keyframe["shape"])),
                Is.EqualTo(new[] { new ShapeValue(0.5f, 0.25f, 1), new ShapeValue(2, 3, 4) }));
        }

        [Test]
        public void A_cone_has_no_top_ring()
        {
            var converted = ConvertOne(Shape("Cone"));

            Assert.That(ReadShape(converted["keyframes"]![0]!["shape"]), Is.EqualTo(new ShapeValue(0, 1, 3)));
        }

        [Test]
        public void A_flat_mesh_has_no_segments_and_no_shape()
        {
            var converted = ConvertOne(SubEffect());

            Assert.That(converted["segments"], Is.Null);
            Assert.That(converted["keyframes"]![0]!["shape"], Is.Null);
        }

        [Test]
        public void Atlas_frames_on_a_cylinder_take_the_mesh_uv_and_are_logged()
        {
            var subEffect = Shape("Cylinder");
            subEffect.EffectType = EffectType.ModelTexture;
            subEffect.VertexShaderIndex = 0;
            subEffect.TextureLists = [DefaultUv, DefaultUv.Reverse().ToArray()];

            Assert.That((string)ConvertOne(subEffect)["uvSource"], Is.EqualTo("mesh"));
            Assert.That(_log.Warnings, Has.Some.Contains("not converted").And.Contains("atlas frames on Cylinder"));
        }

        [Test]
        public void A_rotation_loop_turns_about_the_client_axis_in_degrees_per_second_the_other_way()
        {
            var subEffect = SubEffect();
            subEffect.RotationLoop = 1;
            subEffect.RotationLoopVector = new Vector4(0, 0, 2, MathF.PI);

            var rotationLoop = ConvertOne(subEffect)["rotationLoop"]!;

            Assert.That(Read(rotationLoop["axis"]), Is.EqualTo(Vector3.UnitY));
            Assert.That((float)rotationLoop["speed"], Is.EqualTo(-180).Within(1e-3f));
        }

        [Test]
        public void A_rotation_loop_that_is_off_is_not_written()
        {
            var subEffect = SubEffect();
            subEffect.RotationLoopVector = new Vector4(0, 0, 1, 3);

            Assert.That(ConvertOne(subEffect)["rotationLoop"], Is.Null);
        }

        [Test]
        public void The_whole_effect_rotation_turns_about_the_client_axis_in_degrees_per_second_the_other_way()
        {
            AddEffect("one.eff", new EffFile
            {
                Version = 7,
                PathName = string.Empty,
                SoundName = string.Empty,
                Rotating = 1,
                RotationAxis = Vector3.UnitY,
                RotationVelocity = MathF.PI / 2,
                Effects = [SubEffect()],
            });

            Convert();

            var rotation = JObject.Parse(File.ReadAllText(ConvertedPath("one")))["rotation"]!;

            Assert.That(Read(rotation["axis"]), Is.EqualTo(Vector3.UnitZ));
            Assert.That((float)rotation["speed"], Is.EqualTo(-90).Within(1e-3f));
        }

        [Test]
        public void A_rotation_with_no_axis_is_logged_as_not_converted()
        {
            var subEffect = SubEffect();
            subEffect.RotationLoop = 1;
            subEffect.RotationLoopVector = new Vector4(0, 0, 0, 3);

            Assert.That(ConvertOne(subEffect)["rotationLoop"], Is.Null);
            Assert.That(_log.Warnings, Has.Some.Contains("rotation loop").And.Contains("no length"));
        }

        [Test]
        public void Rotate_to_board_holds_the_file_flag()
        {
            var subEffect = SubEffect();
            subEffect.Billboard = 1;
            subEffect.RotationBoard = 0;

            Assert.That((bool)ConvertOne(subEffect)["rotateToBoard"], Is.False);
        }

        [Test]
        public void Rotate_to_board_is_on_in_files_older_than_version_7()
        {
            var subEffect = SubEffect();
            subEffect.RotationBoard = 0;

            Assert.That((bool)ConvertOne(subEffect, version: 6)["rotateToBoard"], Is.True);
        }

        [Test]
        public void A_path_and_a_sound_are_logged_as_not_converted()
        {
            AddEffect("one.eff", new EffFile
            {
                Version = 7,
                UsePath = 1,
                PathName = "fly.csf",
                UseSound = 1,
                SoundName = "boom.wav",
                Effects = [SubEffect()],
            });

            Convert();

            Assert.That(_log.Warnings.Single(warning => warning.Contains("one")),
                Does.Contain("not converted").And.Contain("path").And.Contain("sound"));
        }

        [Test]
        public void An_unreadable_eff_file_fails_and_is_logged()
        {
            var path = Path.Combine(_client.ClientRoot, "effect", "broken.eff");

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, [99, 0, 0, 0]);

            var result = Convert().Single();

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(_log.Errors, Has.Some.Contains("broken.eff"));
        }

        private static Vector3 Read(JToken vector)
        {
            return new Vector3((float)vector["x"], (float)vector["y"], (float)vector["z"]);
        }

        private static UvRectValue ReadRect(JToken rect)
        {
            return new UvRectValue((float)rect["position"]!["x"], (float)rect["position"]!["y"],
                (float)rect["size"]!["x"], (float)rect["size"]!["y"]);
        }

        private static ShapeValue ReadShape(JToken shape)
        {
            return new ShapeValue((float)shape["topRadius"], (float)shape["bottomRadius"], (float)shape["height"]);
        }
    }
}
