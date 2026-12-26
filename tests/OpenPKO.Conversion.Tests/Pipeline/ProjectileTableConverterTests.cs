using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class ProjectileTableConverterTests
    {
        private FakeClient _client;
        private CaptureLog _log;

        [SetUp]
        public void SetUp()
        {
            _client = new FakeClient();
            _log = new CaptureLog();
        }

        [TearDown]
        public void TearDown()
        {
            _log.Dispose();
            _client.Dispose();
        }

        private void AddEffectFiles(params string[] fileNames)
        {
            foreach (var fileName in fileNames)
            {
                var path = Path.Combine(_client.ClientRoot, "effect", fileName);

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, []);
            }
        }

        private static MagicSingleInfoRecord Projectile(int id, string[] models = null, string[] particles = null,
            int motion = 2, string result = "0", int[] dummies = null)
        {
            return new MagicSingleInfoRecord
            {
                Id = id, Name = "Frozen Arrow", Models = models ?? ["icearrowf.eff"], Velocity = 10,
                Particles = particles ?? [], DummyIndices = dummies ?? (particles ?? []).Select(_ => -1).ToArray(),
                MotionType = motion, LightId = 3, ResultParticle = result,
            };
        }

        private static MagicGroupInfoRecord Group(int id, int[] projectileIds, int[] counts, int emission = 0)
        {
            return new MagicGroupInfoRecord
            {
                Id = id, Name = "Dispersion Bullet", EffectIds = projectileIds, Counts = counts,
                TotalCount = counts.Sum(), EmissionType = emission,
            };
        }

        private static SkillInfoRecord Skill(int id, int skyEffect)
        {
            return new SkillInfoRecord { Id = id, Name = "Skill", SkyEffect = skyEffect };
        }

        private void Convert(MagicSingleInfoRecord[] projectiles, MagicGroupInfoRecord[] groups = null,
            SkillInfoRecord[] skills = null)
        {
            var tables = new ClientTables(null, null, null, null,
                projectiles: new OpenPKO.Legacy.Tables.Table<MagicSingleInfoRecord>([..projectiles]),
                projectileGroups: new OpenPKO.Legacy.Tables.Table<MagicGroupInfoRecord>([..groups ?? []]),
                skills: new OpenPKO.Legacy.Tables.Table<SkillInfoRecord>([..skills ?? []]));

            new TableConverter(_client.Settings(), tables).ConvertAll()
                .Where(result => result.Name is "projectiles" or "projectile-groups")
                .ToList();
        }

        private string ProjectilePath => Path.Combine(_client.OutputRoot, "tables", "projectiles.json");

        private record GroupedProjectile(int ProjectileId, int Count);

        private Dictionary<int, TEntry> Emitted<TEntry>(string fileName) where TEntry : TableEntry
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", fileName));

            return new TableFormat().Read<TEntry>(stream).ToDictionary(entry => entry.Id);
        }

        private Dictionary<int, ProjectileEntry> EmittedProjectiles()
        {
            return Emitted<ProjectileEntry>("projectiles.json");
        }

        private Dictionary<int, ProjectileGroupEntry> EmittedGroups()
        {
            return Emitted<ProjectileGroupEntry>("projectile-groups.json");
        }

        [Test]
        public void A_projectile_writes_every_field_of_the_format()
        {
            AddEffectFiles("IceArrowF.eff", "icearrowf(a).eff", "icearrowf.par", "icearrowh.par");

            Convert([Projectile(20, ["IceArrowF.eff", "icearrowf(a).eff"], ["icearrowf"], result: "icearrowh")]);

            Assert.That(JArray.Parse(File.ReadAllText(ProjectilePath))[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":20,\"modelEffects\":[\"icearrowf\",\"icearrowf(a)\"],\"speed\":10.0,"
                + "\"particleEffects\":[\"icearrowf\"],\"motion\":\"homing\",\"lightId\":3,"
                + "\"resultParticleEffect\":\"icearrowh\"}"));
        }

        [Test]
        public void The_motion_type_selects_the_motion()
        {
            AddEffectFiles("icearrowf.eff");

            Convert(Enumerable.Range(0, 7).Select(motion => Projectile(motion + 1, motion: motion)).ToArray());

            Assert.That(EmittedProjectiles().Values.Select(entry => entry.Motion), Is.EqualTo(new[]
            {
                ProjectileMotion.Drop, ProjectileMotion.Fly, ProjectileMotion.Homing, ProjectileMotion.Afterimage,
                ProjectileMotion.Arc, ProjectileMotion.DirectionLight, ProjectileMotion.Distance,
            }));
        }

        [Test]
        public void Numeric_particle_effect_names_get_their_leading_zeros_back()
        {
            AddEffectFiles("icearrowf.eff", "04000005.par", "01030006.par");

            Convert([Projectile(14, particles: ["4000005"], result: "1030006")]);

            var projectile = EmittedProjectiles()[14];

            Assert.That(projectile.ParticleEffects, Is.EqualTo(new[] { "04000005" }));
            Assert.That(projectile.ResultParticleEffect, Is.EqualTo("01030006"));
        }

        [Test]
        public void A_projectile_with_result_zero_has_no_result_particle_effect()
        {
            AddEffectFiles("icearrowf.eff");

            Convert([Projectile(22)]);

            Assert.That(EmittedProjectiles()[22].ResultParticleEffect, Is.Null);
        }

        [Test]
        public void A_projectile_that_names_an_effect_with_no_file_is_logged_and_does_not_emit()
        {
            AddEffectFiles("icearrowf.eff", "icearrowf.par");

            Convert([
                Projectile(1), Projectile(2, ["gone.eff"]), Projectile(3, particles: ["0"]),
                Projectile(4, result: "gone"), Projectile(5, ["icearrowf.par"]),
            ]);

            Assert.That(EmittedProjectiles().Keys, Is.EqualTo(new[] { 1 }));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "magicsingleinfo 2: 'gone.eff' names no model effect, skipped",
                "magicsingleinfo 3: '0' names no particle effect, skipped",
                "magicsingleinfo 4: 'gone' names no particle effect, skipped",
                "magicsingleinfo 5: 'icearrowf.par' names no model effect, skipped",
            }));
        }

        [Test]
        public void A_projectile_with_no_motion_of_the_original_or_a_model_effect_dummy_is_logged_and_does_not_emit()
        {
            AddEffectFiles("icearrowf.eff", "icearrowf.par");

            Convert([Projectile(1, motion: 7), Projectile(2, particles: ["icearrowf"], dummies: [0]), Projectile(3)]);

            Assert.That(EmittedProjectiles().Keys, Is.EqualTo(new[] { 3 }));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "magicsingleinfo 1: motion type 7 is not a motion of the original, skipped",
                "magicsingleinfo 2: binds a particle effect to a model effect dummy, which is not supported, skipped",
            }));
        }

        [Test]
        public void A_group_writes_its_members_with_their_counts_and_its_emission()
        {
            AddEffectFiles("icearrowf.eff");

            Convert([Projectile(10), Projectile(11)],
                [Group(1, [11], [15], emission: 0), Group(2, [10, 11], [1, 2], emission: 1)]);

            var groups = EmittedGroups();

            Assert.That(groups[1].Emission, Is.EqualTo(ProjectileEmission.Fan));
            Assert.That(groups[2].Emission, Is.EqualTo(ProjectileEmission.Sequence));
            Assert.That(groups[2].Members.Select(member => new GroupedProjectile(member.ProjectileId, member.Count)),
                Is.EqualTo(new[] { new GroupedProjectile(10, 1), new GroupedProjectile(11, 2) }));
        }

        [Test]
        public void A_group_with_a_member_or_an_emission_that_does_not_play_is_logged_and_does_not_emit()
        {
            AddEffectFiles("icearrowf.eff");

            Convert([Projectile(10), Projectile(11, ["gone.eff"])],
                [Group(1, [10, 11], [1, 1]), Group(2, [10], [1], emission: 2), Group(3, [10], [1])]);

            Assert.That(EmittedGroups().Keys, Is.EqualTo(new[] { 3 }));
            Assert.That(_log.Warnings.Skip(1), Is.EqualTo(new[]
            {
                "magicgroupinfo 1: projectiles 11 are not in the projectile table, skipped",
                "magicgroupinfo 2: emission type 2 is not an emission of the original, skipped",
            }));
        }

        [Test]
        public void A_skill_whose_projectile_or_projectile_group_does_not_emit_is_logged()
        {
            AddEffectFiles("icearrowf.eff");

            Convert([Projectile(20)], [Group(2, [20], [1])],
                [Skill(1, 1020), Skill(2, 1063), Skill(3, 2002), Skill(4, 2000), Skill(5, 0), Skill(6, 101)]);

            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 2: projectile 63 is not in the projectile table",
                "skillinfo 4: projectile group 0 is not in the projectile group table",
            }));
        }
    }
}
