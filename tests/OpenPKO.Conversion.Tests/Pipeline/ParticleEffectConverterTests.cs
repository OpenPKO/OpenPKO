using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Effects;
using OpenPKO.Legacy.MindPower.Geometry;
using OpenPKO.Legacy.MindPower.Particles;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class ParticleEffectConverterTests
    {
        private const string Texture = "fire.tga";

        private const uint LatestVersion = 15;

        private const int PointFilter = 1;

        private const int LinearFilter = 2;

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

        private static ParticleEmitter Blast()
        {
            return new ParticleEmitter
            {
                Type = ParticleSystemType.Blast,
                PartName = "smoke",
                ParticleCount = 20,
                TextureName = Texture,
                ModelName = "RectPlane",
                Range = [2, 4, 6],
                FrameSize = [0.5f, 2f],
                FrameAngle = [Vector3.Zero, Vector3.Zero],
                FrameColor = [new RgbaF(1, 1, 1, 1), new RgbaF(1, 0.5f, 0, 0)],
                Billboard = 1,
                SourceBlend = (int)D3DBlend.SrcAlpha,
                DestinationBlend = (int)D3DBlend.One,
                MinFilter = PointFilter,
                MagFilter = PointFilter,
                Life = 0.9f,
                Velocity = 10,
                Direction = new Vector3(0.16f, 0.1f, 0.3f),
                Acceleration = new Vector3(0, 1, 2),
                ModelRangeName = string.Empty,
                Offset = new Vector3(0, 0, 1),
                DelayTime = 0.1f,
                PlayTime = 0.7f,
                HitEffectName = string.Empty,
                Roadom = 3,
            };
        }

        private static ParticleEmitter Model(string modelName = "glow.eff")
        {
            var model = Blast();
            model.Type = ParticleSystemType.Model;
            model.ParticleCount = 1;
            model.TextureName = "0";
            model.ModelName = modelName;
            model.Life = 4.5f;

            return model;
        }

        private static ParticleEmitter Emitter(ParticleSystemType type)
        {
            var emitter = Blast();
            emitter.Type = type;
            emitter.Step = 0.25f;

            return emitter;
        }

        private void AddParticleEffect(string fileName, params ParticleEmitter[] emitters)
        {
            AddParticleEffect(fileName, new ParFile
            {
                Version = LatestVersion,
                PartName = string.Empty,
                Length = 3,
                Emitters = emitters,
                Strips = [],
                Models = [],
            });
        }

        private void AddParticleEffect(string fileName, ParFile file)
        {
            using var stream = File.Create(SourcePath(fileName));

            file.Write(stream);
        }

        private void AddModelEffect(string fileName)
        {
            using var stream = File.Create(SourcePath(fileName));

            new EffFile
            {
                Version = 7,
                PathName = string.Empty,
                SoundName = string.Empty,
                Effects = [],
            }.Write(stream);
        }

        private string SourcePath(string fileName)
        {
            var path = Path.Combine(_client.ClientRoot, "effect", fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(path));

            return path;
        }

        private UnitResult[] Convert()
        {
            return new ConversionPipeline(_client.Settings()).ConvertAll(ContentKind.Effect)
                .Where(result => !EffectConverter.SystemTextures.Contains(result.Name))
                .ToArray();
        }

        private string ConvertedPath(string name)
        {
            return Path.Combine(_client.OutputRoot, "effects", "particles", name + ".json");
        }

        private JArray ReadSystems(string name)
        {
            return (JArray)JObject.Parse(File.ReadAllText(ConvertedPath(name)))["systems"];
        }

        private JObject ConvertOne(ParticleEmitter emitter)
        {
            AddParticleEffect("one.par", emitter);

            Convert();

            return (JObject)ReadSystems("one").Single();
        }

        private static Vector3 Read(JToken vector)
        {
            return new Vector3((float)vector["x"], (float)vector["y"], (float)vector["z"]);
        }

        [Test]
        public void Each_par_file_becomes_one_particle_effect_file_under_its_lowercase_name()
        {
            AddParticleEffect("Smoke.par", Blast());
            AddParticleEffect("speed up.par", Blast());

            var results = Convert();

            Assert.That(results.Select(result => result.Outcome), Is.All.EqualTo(ConversionOutcome.Converted));
            Assert.That(File.Exists(ConvertedPath("smoke")), Is.True);
            Assert.That(File.Exists(ConvertedPath("speed up")), Is.True);
        }

        [Test]
        public void A_system_holds_its_mesh_texture_blend_class_filter_count_and_flags()
        {
            var system = ConvertOne(Blast());

            Assert.That((string)system["mesh"], Is.EqualTo("RectPlane"));
            Assert.That((string)system["texture"], Is.EqualTo("textures/effect/fire.png"));
            Assert.That((string)system["blend"], Is.EqualTo("additive"));
            Assert.That((string)system["textureFilter"], Is.EqualTo("nearest"));
            Assert.That((int)system["particleCount"], Is.EqualTo(20));
            Assert.That((bool)system["billboard"], Is.True);
            Assert.That(system["modelEffect"], Is.Null);
            Assert.That(system["endsWithModelEffect"], Is.Null);
        }

        [Test]
        public void The_texture_filter_is_linear_for_the_linear_filter()
        {
            var source = Blast();
            source.MinFilter = LinearFilter;
            source.MagFilter = LinearFilter;

            Assert.That((string)ConvertOne(source)["textureFilter"], Is.EqualTo("linear"));
        }

        [Test]
        public void A_system_holds_its_offset_in_client_axes_with_its_delay_and_play_time()
        {
            var source = Blast();
            source.Offset = new Vector3(1, 2, 3);

            var system = ConvertOne(source);

            Assert.That(Read(system["offset"]), Is.EqualTo(new Vector3(1, 3, 2)));
            Assert.That((float)system["delay"], Is.EqualTo(0.1f));
            Assert.That((float)system["playTime"], Is.EqualTo(0.7f));
        }

        [Test]
        public void A_file_older_than_version_6_plays_each_system_for_the_file_length()
        {
            var file = new ParFile
            {
                Version = 5,
                PartName = string.Empty,
                Length = 2.5f,
                Emitters = [Blast()],
            };

            AddParticleEffect("old.par", file);

            Convert();

            var system = ReadSystems("old").Single();

            Assert.That((float)system["playTime"], Is.EqualTo(2.5f));
            Assert.That((float)system["delay"], Is.Zero);
        }

        [Test]
        public void A_blast_bursts_from_a_box_with_random_box_velocity_and_random_signs_and_falls_by_its_acceleration()
        {
            var system = ConvertOne(Blast());

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("burst"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("box"));
            Assert.That(Read(system["origin"]!["size"]), Is.EqualTo(new Vector3(2, 6, 4)));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("randomBox"));
            Assert.That((float)system["velocity"]!["speed"], Is.EqualTo(10));
            Assert.That(Read(system["velocity"]!["direction"]), Is.EqualTo(new Vector3(0.16f, 0.3f, -0.1f)),
                "the original takes the Y speed negative, and its random sign keeps the sign draws the same");
            Assert.That((bool)system["velocity"]!["randomSigns"], Is.True);
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("ballistic"));
            Assert.That(Read(system["motion"]!["acceleration"]), Is.EqualTo(new Vector3(0, 2, 1)));
            Assert.That((float)system["lifetime"]!["life"], Is.EqualTo(0.9f));
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(3));
        }

        [TestCase(ParticleSystemType.Blast, 12u, 2)]
        [TestCase(ParticleSystemType.Blast, 13u, 3)]
        [TestCase(ParticleSystemType.Snow, 12u, 4)]
        [TestCase(ParticleSystemType.Fire, 12u, 4)]
        [TestCase(ParticleSystemType.Shrink, 12u, 2)]
        public void The_range_divisor_before_version_13_is_the_original_default_of_its_type(ParticleSystemType type,
            uint version, int rangeDivisor)
        {
            AddParticleEffect("one.par", new ParFile
            {
                Version = version,
                PartName = string.Empty,
                Emitters = [Emitter(type)],
                Strips = [],
                Models = [],
            });

            Convert();

            Assert.That((int)ReadSystems("one").Single()["lifetime"]!["rangeDivisor"], Is.EqualTo(rangeDivisor));
        }

        [Test]
        public void Snow_spawns_continuously_from_a_box_with_random_range_velocity_and_jitter_and_stops_emitting()
        {
            var system = ConvertOne(Emitter(ParticleSystemType.Snow));

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((float)system["spawn"]!["interval"], Is.EqualTo(0.25f));
            Assert.That(system["spawn"]!["spawnAtStart"], Is.Null);
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("box"));
            Assert.That(Read(system["origin"]!["size"]), Is.EqualTo(new Vector3(2, 6, 4)));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("randomRange"));
            Assert.That((float)system["velocity"]!["speed"], Is.EqualTo(10));
            Assert.That(Read(system["velocity"]!["direction"]), Is.EqualTo(new Vector3(0.16f, 0.3f, 0.1f)));
            Assert.That((bool)system["velocity"]!["randomSigns"], Is.True);
            Assert.That((int)system["velocity"]!["rangeDivisor"], Is.EqualTo(3));
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("linear"));
            Assert.That(Read(system["motion"]!["jitter"]), Is.EqualTo(new Vector3(0, 2, 1)));
            Assert.That((string)system["stopBehavior"], Is.EqualTo("stopEmitting"));
            Assert.That(system["end"], Is.Null);
            Assert.That((float)system["lifetime"]!["life"], Is.EqualTo(0.9f));
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(3));
            Assert.That(system["overLife"]!.Count(), Is.EqualTo(2));
        }

        [TestCase(0, 1)]
        [TestCase(10, 0)]
        public void Snow_with_no_up_speed_spawns_no_particle_and_is_skipped_and_logged(float speed, float upFactor)
        {
            var still = Emitter(ParticleSystemType.Snow);
            still.Velocity = speed;
            still.Direction = new Vector3(1, 1, upFactor);

            AddParticleEffect("one.par", still, Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("up speed"));
        }

        [Test]
        public void Fire_moves_at_its_speed_along_its_direction_and_has_a_zero_jitter_with_no_acceleration()
        {
            var source = Emitter(ParticleSystemType.Fire);
            source.Acceleration = Vector3.Zero;

            var system = ConvertOne(source);

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("direction"));
            Assert.That((float)system["velocity"]!["speed"], Is.EqualTo(10));
            Assert.That(Read(system["velocity"]!["direction"]), Is.EqualTo(new Vector3(0.16f, 0.3f, 0.1f)));
            Assert.That(system["velocity"]!["randomSigns"], Is.Null);
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("linear"));
            Assert.That(Read(system["motion"]!["jitter"]), Is.EqualTo(Vector3.Zero),
                "the original takes a random sign in each step, also for a zero acceleration");
            Assert.That((string)system["stopBehavior"], Is.EqualTo("stopEmitting"));
        }

        [Test]
        public void Fire_with_a_hit_effect_and_a_path_starts_the_hit_effect_at_the_end_of_the_path()
        {
            AddParticleEffect("Spark.par", Blast());

            var source = WithPath(Emitter(ParticleSystemType.Fire));
            source.HitEffectName = "Spark.par";

            var system = ConvertOne(source);

            Assert.That((string)system["hitEffect"], Is.EqualTo("spark"));
            Assert.That((string)system["end"]!["kind"], Is.EqualTo("pathEnd"));
            Assert.That((string)system["stopBehavior"], Is.EqualTo("stopEmitting"));
        }

        [Test]
        public void Fire_with_a_hit_effect_that_names_no_particle_effect_still_stops_at_the_end_of_its_path()
        {
            var source = WithPath(Emitter(ParticleSystemType.Fire));
            source.HitEffectName = "gone.par";

            var system = ConvertOne(source);

            Assert.That(system["hitEffect"], Is.Null);
            Assert.That((string)system["end"]!["kind"], Is.EqualTo("pathEnd"));
        }

        [Test]
        public void Fire_with_a_hit_effect_and_no_path_is_skipped_and_logged()
        {
            AddParticleEffect("Spark.par", Blast());

            var source = Emitter(ParticleSystemType.Fire);
            source.HitEffectName = "Spark.par";

            AddParticleEffect("one.par", source, Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("hit effect and no path"));
        }

        [Test]
        public void Fire_with_a_path_and_no_hit_effect_has_no_end_rule()
        {
            var system = ConvertOne(WithPath(Emitter(ParticleSystemType.Fire)));

            Assert.That(system["end"], Is.Null);
            Assert.That(system["path"], Is.Not.Null);
        }

        [Test]
        public void A_ripple_spawns_its_first_particle_at_the_start_and_stays_where_it_spawns()
        {
            var system = ConvertOne(Emitter(ParticleSystemType.Ripple));

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((bool)system["spawn"]!["spawnAtStart"], Is.True);
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("box"));
            Assert.That(system["velocity"], Is.Null);
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("linear"));
            Assert.That(system["motion"]!["jitter"], Is.Null);
            Assert.That(system["stopBehavior"], Is.Null);
        }

        [Test]
        public void Shrink_moves_toward_the_centre_and_stops_half_a_metre_from_it()
        {
            var system = ConvertOne(Emitter(ParticleSystemType.Shrink));

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("towardCenter"));
            Assert.That((float)system["velocity"]!["speed"], Is.EqualTo(10));
            Assert.That(system["velocity"]!["direction"], Is.Null);
            Assert.That((string)system["end"]!["kind"], Is.EqualTo("centerDistance"));
            Assert.That((float)system["end"]!["distance"], Is.EqualTo(0.5f));
            Assert.That((string)system["stopBehavior"], Is.EqualTo("stopEmitting"));
            Assert.That(system["alignToVelocity"], Is.Null);
            Assert.That((bool)system["billboard"], Is.True);
        }

        [TestCase(ParticleSystemType.Shrink)]
        [TestCase(ParticleSystemType.Range2)]
        public void The_model_effect_of_a_shrink_or_range2_aligns_to_its_velocity(ParticleSystemType type)
        {
            AddModelEffect("glow.eff");

            var source = Emitter(type);
            source.ModelName = "glow.eff";

            var system = ConvertOne(source);

            Assert.That((bool)system["alignToVelocity"], Is.True);
            Assert.That((bool)system["billboard"], Is.False);
            Assert.That(system["endsWithModelEffect"], Is.Null);
        }

        [Test]
        public void Range2_with_a_hit_effect_starts_it_at_the_ground_contact()
        {
            AddParticleEffect("Spark.par", Blast());

            var source = Emitter(ParticleSystemType.Range2);
            source.HitEffectName = "Spark.par";

            var system = ConvertOne(source);

            Assert.That((string)system["hitEffect"], Is.EqualTo("spark"));
            Assert.That((string)system["end"]!["kind"], Is.EqualTo("groundContact"));
        }

        [Test]
        public void Range2_spawns_on_the_box_top_for_its_life_and_its_particles_stop_at_the_ground()
        {
            var source = Emitter(ParticleSystemType.Range2);
            source.HitEffectName = string.Empty;

            var system = ConvertOne(source);

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((float)system["spawn"]!["duration"], Is.EqualTo(0.9f));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("boxTop"));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("direction"));
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("linear"));
            Assert.That((string)system["end"]!["kind"], Is.EqualTo("groundContact"));
            Assert.That(system["lifetime"], Is.Null);
            Assert.That(system["stopBehavior"], Is.Null);

            var key = system["overLife"]!.Single();

            Assert.That((float)key["size"], Is.EqualTo(0.5f));
            Assert.That((string)key["color"], Is.EqualTo("#FFFFFFFF"), "the original draws a range2 particle white");
            Assert.That(Read(key["angle"]), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void A_strip_shows_its_first_key_at_the_corner_of_its_range_with_no_lifetime()
        {
            var source = Emitter(ParticleSystemType.Strip);
            source.Offset = new Vector3(1, 2, 3);
            source.Life = 0;

            var system = ConvertOne(source);

            Assert.That((int)system["particleCount"], Is.EqualTo(1));
            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("single"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("boxCenter"));
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("none"));
            Assert.That(system["velocity"], Is.Null);
            Assert.That(system["lifetime"], Is.Null);
            Assert.That(Read(system["offset"]), Is.EqualTo(new Vector3(0, 0, 0)),
                "the offset (1, 3, 2) minus half the range (1, 3, 2)");
            Assert.That((float)system["overLife"]!.Single()["size"], Is.EqualTo(0.5f));
        }

        [Test]
        public void A_shade_is_one_decal_at_the_corner_of_its_range_that_shows_each_key_for_one_life()
        {
            var source = Emitter(ParticleSystemType.Shade);
            source.Offset = new Vector3(1, 2, 3);
            source.FrameSize = [4, 3, 3];
            source.FrameAngle = [Vector3.One, Vector3.One, Vector3.One];
            source.FrameColor = [new RgbaF(1, 1, 1, 1), new RgbaF(1, 1, 1, 1), new RgbaF(1, 1, 1, 0)];
            source.Life = 2;

            var system = ConvertOne(source);

            Assert.That((bool)system["decal"], Is.True);
            Assert.That(system["mesh"], Is.Null);
            Assert.That((string)system["texture"], Is.EqualTo("textures/effect/fire.png"));
            Assert.That((bool)system["billboard"], Is.False);
            Assert.That((int)system["particleCount"], Is.EqualTo(1));
            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("oneShot"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("boxCenter"));
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("none"));
            Assert.That(system["velocity"], Is.Null);
            Assert.That((float)system["lifetime"]!["life"], Is.EqualTo(6f), "three keys of one life each");
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(1));
            Assert.That(Read(system["offset"]), Is.EqualTo(new Vector3(0, 0, 0)),
                "the offset (1, 3, 2) minus half the range (1, 3, 2)");
            Assert.That(system["overLife"]!.Select(key => (float)key["size"]), Is.All.EqualTo(5f),
                "the original texture covers the first size plus one metre");
            Assert.That(system["overLife"]!.Select(key => (string)key["color"]),
                Is.EqualTo(new[] { "#FFFFFFFF", "#FFFFFFFF", "#FFFFFF00" }));
            Assert.That(system["overLife"]!.Select(key => Read(key["angle"])), Is.All.EqualTo(Vector3.Zero));
        }

        [Test]
        public void A_strip_with_a_model_effect_ends_with_it()
        {
            AddModelEffect("glow.eff");

            var source = Emitter(ParticleSystemType.Strip);
            source.ModelName = "glow.eff";

            Assert.That((bool)ConvertOne(source)["endsWithModelEffect"], Is.True);
        }

        [Test]
        public void A_model_shows_its_model_effect_at_the_box_centre_and_ends_with_it()
        {
            AddModelEffect("glow.eff");

            var system = ConvertOne(Model("Glow.eff"));

            Assert.That((string)system["modelEffect"], Is.EqualTo("glow"));
            Assert.That(system["mesh"], Is.Null);
            Assert.That(system["texture"], Is.Null);
            Assert.That(system["blend"], Is.Null);
            Assert.That(system["textureFilter"], Is.Null);
            Assert.That((bool)system["endsWithModelEffect"], Is.True);
            Assert.That((int)system["particleCount"], Is.EqualTo(1));
            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("single"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("boxCenter"));
            Assert.That(system["origin"]!["size"], Is.Null);
            Assert.That(system["velocity"], Is.Null);
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("none"));
            Assert.That((float)system["lifetime"]!["life"], Is.EqualTo(4.5f));
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(1),
                "the original gives a model the full life");
        }

        [TestCase(ParticleSystemType.Model, 0, 0, true)]
        [TestCase(ParticleSystemType.Strip, 0, 0, true)]
        [TestCase(ParticleSystemType.Model, 1, 0, false)]
        [TestCase(ParticleSystemType.Model, 0, 1, false)]
        [TestCase(ParticleSystemType.Arrow, 0, 0, false)]
        public void A_model_or_strip_model_effect_that_is_no_billboard_and_has_no_model_direction_binds_to_the_dummy(
            ParticleSystemType type, byte billboard, byte modelDirection, bool bindsToDummy)
        {
            AddModelEffect("glow.eff");

            var source = Model();
            source.Type = type;
            source.Billboard = billboard;
            source.ModelDirection = modelDirection;

            Assert.That((bool?)ConvertOne(source)["bindsToDummy"] ?? false, Is.EqualTo(bindsToDummy));
        }

        [TestCase(0, true)]
        [TestCase(1, false)]
        public void A_ripple_that_is_no_billboard_binds_at_spawn(byte billboard, bool bindsAtSpawn)
        {
            var source = Model("RectPlane");
            source.Type = ParticleSystemType.Ripple;
            source.TextureName = Texture;
            source.Billboard = billboard;

            var system = ConvertOne(source);

            Assert.That((bool?)system["bindsAtSpawn"] ?? false, Is.EqualTo(bindsAtSpawn));
            Assert.That(system["bindsToDummy"], Is.Null);
        }

        [Test]
        public void A_model_with_a_mesh_does_not_bind_to_the_dummy()
        {
            var source = Model("RectPlane");
            source.TextureName = Texture;
            source.Billboard = 0;

            Assert.That(ConvertOne(source)["bindsToDummy"], Is.Null);
        }

        [Test]
        public void A_model_with_a_mesh_shows_the_mesh_and_does_not_end_with_a_model_effect()
        {
            var source = Model("RectPlane");
            source.TextureName = Texture;

            var system = ConvertOne(source);

            Assert.That((string)system["mesh"], Is.EqualTo("RectPlane"));
            Assert.That((string)system["texture"], Is.EqualTo("textures/effect/fire.png"));
            Assert.That(system["endsWithModelEffect"], Is.Null);
        }

        [Test]
        public void A_system_with_a_missing_model_effect_is_skipped_and_logged()
        {
            AddParticleEffect("one.par", Model("gone.eff"), Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("gone.eff"));
        }

        [Test]
        public void A_system_with_a_missing_texture_is_skipped_and_logged()
        {
            var missing = Blast();
            missing.TextureName = "gone";

            AddParticleEffect("one.par", missing, Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("gone"));
        }

        [Test]
        public void The_over_life_keys_hold_size_color_and_angle_in_client_axes_and_degrees()
        {
            var source = Blast();
            source.FrameSize = [0.5f];
            source.FrameAngle = [new Vector3(MathF.PI / 2, MathF.PI / 4, MathF.PI / 6)];
            source.FrameColor = [new RgbaF(1, 0.5f, 0, 0.25f)];

            var key = ConvertOne(source)["overLife"]!.Single();

            Assert.That((float)key["size"], Is.EqualTo(0.5f));
            Assert.That((string)key["color"], Is.EqualTo("#FF800040"));
            Assert.That(Vector3.Distance(Read(key["angle"]), new Vector3(-90, -30, -45)), Is.LessThan(1e-3f),
                "pitch, roll and yaw become the client X, Y and Z angles, in the other direction");
        }

        [Test]
        public void A_hit_effect_names_the_particle_effect_without_its_extension()
        {
            AddParticleEffect("Spark.par", Blast());

            var source = Blast();
            source.HitEffectName = "Spark.par";

            Assert.That((string)ConvertOne(source)["hitEffect"], Is.EqualTo("spark"));
        }

        [TestCase("gone.par")]
        [TestCase("hlcb.effeff")]
        public void A_hit_effect_that_names_no_particle_effect_is_dropped_and_logged(string hitEffect)
        {
            var source = Blast();
            source.HitEffectName = hitEffect;

            Assert.That(ConvertOne(source)["hitEffect"], Is.Null);
            Assert.That(_log.Warnings, Has.Some.Contains(hitEffect));
        }

        [TestCase(ParticleSystemType.Blast2)]
        [TestCase(ParticleSystemType.Blast3)]
        [TestCase(ParticleSystemType.Range)]
        public void A_system_of_a_type_that_no_module_set_covers_is_skipped_and_logged(ParticleSystemType type)
        {
            var other = Blast();
            other.Type = type;

            AddParticleEffect("one.par", other, Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains(type.ToString()));
        }

        private static ParticleEmitter WithPath(ParticleEmitter emitter, params Vector3[] points)
        {
            Vector3[] pathPoints = points.Length > 0 ? points : [Vector3.Zero, new Vector3(1, 2, 3)];

            emitter.UsePath = 1;
            emitter.Path = new EffectPath
            {
                Velocity = 1.5f,
                PathPoints = pathPoints,
                Directions = pathPoints.Skip(1).ToArray(),
                Distances = pathPoints.Skip(1).Select(_ => new EffectPathDistanceSlot()).ToArray(),
            };

            return emitter;
        }

        [Test]
        public void A_path_holds_its_speed_and_its_points_in_client_axes()
        {
            var system = ConvertOne(WithPath(Blast()));

            Assert.That((float)system["path"]!["speed"], Is.EqualTo(1.5f));
            Assert.That(system["path"]!["points"]!.Select(Read),
                Is.EqualTo(new[] { Vector3.Zero, new Vector3(1, 3, 2) }));
        }

        [Test]
        public void A_system_with_a_path_of_less_than_two_points_is_skipped_and_logged()
        {
            AddParticleEffect("one.par", WithPath(Blast(), Vector3.Zero), Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("path has 1 points"));
        }

        [Test]
        public void Wind_spirals_out_along_y_and_up_along_z_and_turns_the_other_way_about_the_up_axis()
        {
            var source = Emitter(ParticleSystemType.Wind);
            source.Velocity = MathF.PI;
            source.Direction = new Vector3(5, 3, 4);

            var system = ConvertOne(source);

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((float)system["spawn"]!["interval"], Is.EqualTo(0.25f));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("box"));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("direction"));
            Assert.That((float)system["velocity"]!["speed"], Is.EqualTo(5));
            Assert.That(Read(system["velocity"]!["direction"]), Is.EqualTo(new Vector3(0, 4, 3)),
                "the original has no X direction, grows out along Y and up along Z");
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("spiral"));
            Assert.That((float)system["motion"]!["orbitSpeed"], Is.EqualTo(-180).Within(1e-3f));
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(1), "the original gives the full life");
            Assert.That(system["overLife"]!.Select(key => Read(key["angle"])), Is.All.EqualTo(Vector3.Zero),
                "the original does not turn a wind particle by its keys");
        }

        [Test]
        public void Round_places_its_particles_on_a_ring_of_the_y_range_that_orbits_and_loops_its_keys()
        {
            var source = Emitter(ParticleSystemType.Round);
            source.Velocity = MathF.PI / 2;

            var system = ConvertOne(source);

            Assert.That((int)system["particleCount"], Is.EqualTo(20));
            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("oneShot"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("ring"));
            Assert.That((float)system["origin"]!["radius"], Is.EqualTo(4));
            Assert.That(system["velocity"], Is.Null);
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("orbit"));
            Assert.That((float)system["motion"]!["orbitSpeed"], Is.EqualTo(-90).Within(1e-3f));
            Assert.That((bool)system["lifetime"]!["loops"], Is.True);
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(1));
            Assert.That(Read(system["offset"]), Is.EqualTo(new Vector3(0, 1, 0)), "the ring is around the offset");
        }

        [Test]
        public void Dummy_spawns_on_the_segment_and_moves_along_its_direction_with_a_jitter()
        {
            var system = ConvertOne(Emitter(ParticleSystemType.Dummy));

            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("continuous"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("segment"));
            Assert.That((string)system["velocity"]!["kind"], Is.EqualTo("direction"));
            Assert.That(Read(system["velocity"]!["direction"]), Is.EqualTo(new Vector3(0.16f, 0.3f, 0.1f)));
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("linear"));
            Assert.That(Read(system["motion"]!["jitter"]), Is.EqualTo(new Vector3(0, 2, 1)));
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(3));
        }

        [Test]
        public void Arrow_shows_its_model_effect_as_a_model_with_no_billboard_and_no_angle()
        {
            AddModelEffect("glow.eff");

            var source = Model();
            source.Type = ParticleSystemType.Arrow;
            source.ParticleCount = 5;
            source.FrameAngle = [Vector3.One, Vector3.One];

            var system = ConvertOne(source);

            Assert.That((int)system["particleCount"], Is.EqualTo(1));
            Assert.That((string)system["spawn"]!["kind"], Is.EqualTo("single"));
            Assert.That((string)system["origin"]!["kind"], Is.EqualTo("boxCenter"));
            Assert.That((string)system["motion"]!["kind"], Is.EqualTo("none"));
            Assert.That((bool)system["endsWithModelEffect"], Is.True);
            Assert.That((bool)system["billboard"], Is.False, "the original does not turn it to the camera");
            Assert.That((int)system["lifetime"]!["rangeDivisor"], Is.EqualTo(1));
            Assert.That(system["overLife"]!.Select(key => Read(key["angle"])), Is.All.EqualTo(Vector3.Zero));
        }

        [Test]
        public void A_system_with_model_point_ranges_is_skipped_and_logged()
        {
            var withPoints = Blast();
            withPoints.ModelRangeFlag = 1;
            withPoints.PointRanges = [Vector3.Zero];

            AddParticleEffect("one.par", withPoints, Blast());

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("point ranges"));
        }

        private static ParticleStrip Strip()
        {
            return new ParticleStrip
            {
                MaxLength = 101,
                Dummy = [1, 2],
                Color = new RgbaF(1, 0.5f, 0, 1),
                Life = 0.5f,
                Step = 0.03f,
                TextureName = "fire",
                SourceBlend = (int)D3DBlend.SrcAlpha,
                DestinationBlend = (int)D3DBlend.One,
            };
        }

        private JArray ConvertStrips(params ParticleStrip[] strips)
        {
            AddParticleEffect("one.par", new ParFile
            {
                Version = LatestVersion,
                PartName = string.Empty,
                Emitters = [],
                Strips = strips,
                Models = [],
            });

            Convert();

            return (JArray)JObject.Parse(File.ReadAllText(ConvertedPath("one")))["strips"];
        }

        [Test]
        public void A_strip_holds_its_dummies_sample_count_interval_life_color_texture_and_blend_class()
        {
            var strip = ConvertStrips(Strip()).Single();

            Assert.That((uint)strip["startDummy"], Is.EqualTo(1));
            Assert.That((uint)strip["endDummy"], Is.EqualTo(2));
            Assert.That((int)strip["maxSamples"], Is.EqualTo(51),
                "the original stops when its vertex count, two for each sample, gets to the length");
            Assert.That((float)strip["interval"], Is.EqualTo(0.03f));
            Assert.That((float)strip["life"], Is.EqualTo(0.5f));
            Assert.That((string)strip["color"], Is.EqualTo("#FF8000FF"));
            Assert.That((string)strip["texture"], Is.EqualTo("textures/effect/fire.png"));
            Assert.That((string)strip["blend"], Is.EqualTo("additive"));
            Assert.That(_log.Warnings, Has.None.Contains("strips"));
        }

        [Test]
        public void A_strip_with_a_negative_dummy_a_missing_texture_or_no_life_is_skipped_and_logged()
        {
            var negativeDummy = Strip();
            negativeDummy.Dummy = [-1, 2];
            var missingTexture = Strip();
            missingTexture.TextureName = "missing";
            var noLife = Strip();
            noLife.Life = 0;

            var strips = ConvertStrips(negativeDummy, missingTexture, noLife, Strip());

            Assert.That(strips.Count, Is.EqualTo(1));
            Assert.That(_log.Warnings.Count(warning => warning.Contains("strip")), Is.EqualTo(3));
        }

        [Test]
        public void Character_model_blocks_are_skipped_and_logged()
        {
            AddParticleEffect("one.par", new ParFile
            {
                Version = LatestVersion,
                PartName = string.Empty,
                Emitters = [Blast()],
                Strips = [],
                Models = [new ParticleModel()],
            });

            Convert();

            Assert.That(ReadSystems("one").Count, Is.EqualTo(1));
            Assert.That(_log.Warnings, Has.Some.Contains("character models"));
        }

        [Test]
        public void The_model_direction_of_a_fire_and_mediay_are_logged_as_not_converted()
        {
            var source = Model("RectPlane");
            source.TextureName = Texture;
            source.Type = ParticleSystemType.Fire;
            source.ModelDirection = 1;
            source.Mediay = 1;

            ConvertOne(source);

            Assert.That(_log.Warnings, Has.Some.Contains("model direction").And.Contains("mediay"));
        }

        [TestCase(ParticleSystemType.Model, 0, 1, true)]
        [TestCase(ParticleSystemType.Strip, 0, 1, true)]
        [TestCase(ParticleSystemType.Model, 1, 1, false)]
        [TestCase(ParticleSystemType.Model, 0, 0, false)]
        public void A_model_or_strip_model_effect_that_is_no_billboard_keeps_its_model_direction(
            ParticleSystemType type, byte billboard, byte modelDirection, bool hasModelDirection)
        {
            AddModelEffect("glow.eff");

            var source = Model();
            source.Type = type;
            source.Billboard = billboard;
            source.ModelDirection = modelDirection;

            Assert.That((bool?)ConvertOne(source)["hasModelDirection"] ?? false, Is.EqualTo(hasModelDirection));
            Assert.That(_log.Warnings, Has.None.Contains("model direction"));
        }
    }
}
