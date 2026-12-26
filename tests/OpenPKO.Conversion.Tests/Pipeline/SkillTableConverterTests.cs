using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Conversion.Textures;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;
using SkillType = OpenPKO.Contracts.Tables.Skills.SkillType;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class SkillTableConverterTests
    {
        private FakeClient _client;
        private CaptureLog _log;

        [SetUp]
        public void SetUp()
        {
            _client = new FakeClient();
            _log = new CaptureLog();
            AddSound("music/sound/combat/79.wav", WaveBytes.PcmFormat);
            AddSound("music/sound/combat/80.wav", WaveBytes.PcmFormat);
            AddSound("music/sound/combat/99.wav", WaveBytes.AdpcmFormat);
        }

        [TearDown]
        public void TearDown()
        {
            _log.Dispose();
            _client.Dispose();
        }

        private static readonly MusicInfoRecord[] Sounds =
        [
            new MusicInfoRecord { Id = 79, Name = "music/sound/combat/79.wav", IsSound = true },
            new MusicInfoRecord { Id = 80, Name = "music/sound/combat/80.wav", IsSound = true },
            new MusicInfoRecord { Id = 81, Name = "music/sound/combat/81.wav", IsSound = true },
            new MusicInfoRecord { Id = 99, Name = "music/sound/combat/99.wav", IsSound = true },
        ];

        private static SkillInfoRecord InfernoBlast()
        {
            return new SkillInfoRecord
            {
                Id = 61, Name = "Inferno Blast", FightType = SkillFightType.Fight, JobRequirements = "4,10;12,10",
                EquipRequirements = ["1,-1", "1,1;1,2", "1,-1"], ConchRequirements = "5,1,29", Phase = 1,
                Type = OpenPKO.Legacy.Tables.Records.SkillType.Active, Helpful = false, LevelDemand = -1,
                PrerequisiteSkills = "66,2", PointExpend = 1, SourceType = SkillSourceType.Human,
                TargetHabitat = SkillTargetHabitat.Land, ApplyDistance = 600, ApplyTarget = SkillApplyTarget.Enemy,
                ApplyType = 2, Angle = 45, Radius = 400, RangeShape = 2, PrepareScript = "Skill_Ssd_Prepare",
                RangeStateScript = "SkillArea_State_Ssd", UseSpScript = "SkillSp_Ssd", UseEndureScript = "7",
                UseEnergyScript = "0", SetRangeScript = "SkillArea_Sector_Ssd", UseScript = "Skill_Ssd_Begin",
                EffectScript = "Skill_Ssd_End", ActiveScript = "Skill_Ssd_On", InactiveScript = "Skill_Ssd_Off",
                StateId = 0, SelfAttr = "5,1", SelfEffect = "3", ItemExpend = "1,2", BeingTime = 4, TargetAttr = "2",
                SplashParam = 1, TargetPersistEffect = 1, SplashPersistEffect = 1, MorphId = 1, SummonId = 1,
                PreTime = 1, CooldownScript = "1500", ActionHarm = 2, RandomPose = true, ActionPoses = [7, 8, -1],
                ActionKeyFrame = 0, AttackSound = 79, ActionDummyLinks = [1, -1], ActionEffects = [803, 804],
                ActionEffectTypes = [0, 0], ItemDummyLink = 1, ItemEffect1 = [218, -1], ItemEffect2 = [0, 0],
                SkyEffectActionKeyFrame = 0, SkyEffectActionDummyLink = 2, SkyEffectItemDummyLink = 1,
                SkyEffect = 1012, SkySpeed = 1600, HitSound = 80, TargetDummyLink = 2, TargetEffectId = 130,
                TargetEffectTime = 0, AgroundEffectId = 223, WaterEffectId = 315, Icon = "s0061.png", PlayCount = 0,
                Operations = [0], DescribeHint = "Blasts the target", EffectHint = "Fire damage",
                ExpendHint = "Uses SP",
            };
        }

        private static SkillInfoRecord Skill(int id)
        {
            return new SkillInfoRecord { Id = id, Name = $"Skill {id}" };
        }

        private static SkillEffectRecord Thunderstorm()
        {
            return new SkillEffectRecord
            {
                Id = 9, Name = "Thunderstorm", Frequency = 1, OnTransferScript = "State_Xw_Tran",
                AddStateScript = "State_X_Add", RemoveStateScript = "State_X_Rem", AddType = 1, CanCancel = true,
                CanMove = false, CanMagicSkill = false, CanGeneralSkill = false, CanTrade = false, CanUseItem = false,
                Unbeatable = false, CanBeItemTarget = false, CanBeSkillTarget = false, NoHide = false, NoShow = true,
                CanOperateItems = false, CanTalkToNpc = false, ReleaseEffectId = 5, ScreenEffect = 6,
                ActBehaviors = [11, 0, 0], ChargeLink = 7, AreaEffect = 292, ShowCenterOnly = false, ShowDizzy = true,
                Effect = 178, EffectDummy = 1, HitEffect = 7, HitEffectDummy = 8, Icon = 9,
                LevelIcons = ["s0234", "0", "s0235", "0", "0"], Description = "Calls a storm", Color = 1566795,
            };
        }

        private static SkillEffectRecord State(int id)
        {
            return new SkillEffectRecord
            {
                Id = id, Name = $"State {id}", Frequency = -1, AddType = 1, CanMove = true, CanMagicSkill = true,
                CanGeneralSkill = true, CanTrade = true, CanUseItem = true, Unbeatable = true, CanBeItemTarget = true,
                CanBeSkillTarget = true, NoHide = true, NoShow = true, CanOperateItems = true, CanTalkToNpc = true,
                EffectDummy = -1, ChargeLink = -1, LevelIcons = ["0", "0"], OnTransferScript = "0",
                AddStateScript = "0", RemoveStateScript = "0", Description = "0",
            };
        }

        private void Convert(SkillInfoRecord[] skills = null, SkillEffectRecord[] states = null)
        {
            var tables = new ClientTables(null, null, null, null,
                music: new OpenPKO.Legacy.Tables.Table<MusicInfoRecord>([..Sounds]),
                skills: new OpenPKO.Legacy.Tables.Table<SkillInfoRecord>([..skills ?? []]),
                skillStates: new OpenPKO.Legacy.Tables.Table<SkillEffectRecord>([..states ?? []]));

            new TableConverter(_client.Settings(), tables).ConvertAll()
                .Where(result => result.Name is "skills" or "skill-states")
                .ToList();
        }

        private string TablePath(string fileName)
        {
            return Path.Combine(_client.OutputRoot, "tables", fileName);
        }

        private Dictionary<int, TEntry> Emitted<TEntry>(string fileName) where TEntry : TableEntry
        {
            using var stream = File.OpenRead(TablePath(fileName));

            return new TableFormat().Read<TEntry>(stream).ToDictionary(entry => entry.Id);
        }

        private void AddSound(string contentPath, ushort formatTag)
        {
            var path = Path.Combine(_client.ClientRoot, contentPath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, WaveBytes.Write(formatTag));
        }

        private byte[] AddIcon(string fileName)
        {
            var png = TextureConversion.ToPng(File.ReadAllBytes(Fixtures.Path("dds/010022.dds")));
            var path = Path.Combine(_client.ClientRoot, "texture", "icon", fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, png);

            return png;
        }

        private SkillEntry EmittedSkill(SkillInfoRecord skill)
        {
            Convert([skill]);

            return Emitted<SkillEntry>("skills.json")[skill.Id];
        }

        private SkillStateEntry EmittedState(SkillEffectRecord state)
        {
            Convert(states: [state]);

            return Emitted<SkillStateEntry>("skill-states.json")[state.Id];
        }

        private string EmittedJson(string fileName)
        {
            return JArray.Parse(File.ReadAllText(TablePath(fileName)))[0].ToString(Formatting.None);
        }

        private record Value(float Number, string Script);

        private static Value ValueOf(LevelValue value)
        {
            return value == null ? null : new Value(value.Number, value.Script);
        }

        private record Match(int Slot, int? TypeId, int? ItemId);

        [Test]
        public void A_skill_writes_every_field_of_the_format_and_no_dropped_column()
        {
            AddIcon("s0061.png");
            Convert([InfernoBlast()]);

            Assert.That(EmittedJson("skills.json"), Is.EqualTo(
                "{\"id\":61,\"name\":\"Inferno Blast\",\"iconPath\":\"textures/icons/s0061.png\","
                + "\"hint\":{\"description\":\"Blasts the target\",\"effect\":\"Fire damage\",\"cost\":\"Uses SP\"},"
                + "\"category\":\"fight\",\"type\":\"active\",\"isHelpful\":false,\"requiredJobIds\":[4,12],"
                + "\"requiredSkills\":{\"66\":2},\"requiredEquipment\":[[{\"slot\":9,\"typeId\":1},"
                + "{\"slot\":9,\"typeId\":2}],[{\"slot\":5,\"typeId\":29}]],\"requiredShipPartIds\":[],"
                + "\"isShipSkill\":false,\"maxLevel\":10,"
                + "\"skillPointCost\":1,\"isPlayerUpgradable\":true,\"showsAsUsable\":false,"
                + "\"enableScript\":\"Skill_Ssd_On\","
                + "\"disableScript\":\"Skill_Ssd_Off\",\"target\":{\"type\":\"enemy\",\"terrain\":\"land\","
                + "\"distance\":6.0,\"area\":{\"kind\":\"area\",\"shape\":\"fan\",\"radius\":4.0,\"angle\":45,"
                + "\"script\":\"SkillArea_Sector_Ssd\",\"stateScript\":\"SkillArea_State_Ssd\"}},"
                + "\"cast\":{\"spCost\":\"SkillSp_Ssd\",\"energyCost\":0.0,\"cooldown\":1.5,\"repeats\":false,"
                + "\"operations\":[],\"toggleStateId\":0,\"script\":\"Skill_Ssd_Begin\",\"actionIds\":[7,8],"
                + "\"picksRandomAction\":true,\"sounds\":[{\"at\":\"hit\",\"path\":\"music/sound/combat/79.wav\"}],"
                + "\"effects\":[{\"at\":\"hit\",\"effectId\":803,\"dummy\":1},{\"at\":\"hit\",\"effectId\":804},"
                + "{\"at\":\"begin\",\"effectId\":218,\"itemDummy\":1}],\"projectile\":{\"at\":\"hit\","
                + "\"projectileId\":12,\"speed\":16.0,\"dummy\":2,\"itemDummy\":1}},"
                + "\"impact\":{\"trigger\":\"projectile\",\"script\":\"Skill_Ssd_End\",\"targetDummy\":2,\"effectId\":130,"
                + "\"soundPath\":\"music/sound/combat/80.wav\",\"groundEffectId\":223,\"waterEffectId\":315}}"));
            Assert.That(_log.Warnings, Is.Empty);
        }

        [Test]
        public void A_per_level_value_is_a_number_or_a_lua_name_and_reads_back_as_it_was_written()
        {
            var skill = Skill(74);
            skill.UseSpScript = "297";
            skill.UseEnergyScript = "SkillEnergy_Jf";

            var cast = EmittedSkill(skill).Cast;

            Assert.That(ValueOf(cast.SpCost), Is.EqualTo(new Value(297f, null)));
            Assert.That(ValueOf(cast.EnergyCost), Is.EqualTo(new Value(0f, "SkillEnergy_Jf")));
        }

        [Test]
        public void A_cooldown_number_is_in_seconds_a_lua_name_stays_and_zero_writes_no_field()
        {
            var timed = Skill(1);
            timed.CooldownScript = "2000";
            var scripted = Skill(2);
            scripted.CooldownScript = "SkillCooldown_Gwptjn";
            var attackSpeed = Skill(3);
            attackSpeed.CooldownScript = "0";

            Convert([timed, scripted, attackSpeed]);

            var skills = Emitted<SkillEntry>("skills.json");

            Assert.That(ValueOf(skills[1].Cast.Cooldown), Is.EqualTo(new Value(2f, null)));
            Assert.That(ValueOf(skills[2].Cast.Cooldown), Is.EqualTo(new Value(0f, "SkillCooldown_Gwptjn")));
            Assert.That(skills[3].Cast.Cooldown, Is.Null, "the skill uses the attack speed");
            Assert.That(JArray.Parse(File.ReadAllText(TablePath("skills.json")))[2]["cast"]!["cooldown"], Is.Null);
        }

        [Test]
        public void An_expression_cooldown_takes_the_atoi_result_of_the_original_server_and_is_logged()
        {
            var icyArrow = Skill(6);
            icyArrow.CooldownScript = "sklv(0)*600";
            var sacredRay = Skill(17);
            sacredRay.CooldownScript = "10000-sklv(0)*500";

            Convert([icyArrow, sacredRay]);

            var skills = Emitted<SkillEntry>("skills.json");

            Assert.That(skills[6].Cast.Cooldown, Is.Null);
            Assert.That(ValueOf(skills[17].Cast.Cooldown), Is.EqualTo(new Value(10f, null)));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 6 'Skill 6': cooldown 'sklv(0)*600' is no number and no Lua name, so it takes 0 as the "
                + "original server does",
                "skillinfo 17 'Skill 17': cooldown '10000-sklv(0)*500' is no number and no Lua name, so it takes "
                + "10000 as the original server does",
            }));
        }

        [Test]
        public void A_skill_any_job_can_learn_requires_no_job_and_keeps_its_max_level()
        {
            var skill = Skill(25);
            skill.JobRequirements = "-1,10";

            var entry = EmittedSkill(skill);

            Assert.That(entry.RequiredJobIds, Is.Empty);
            Assert.That(entry.MaxLevel, Is.EqualTo(10));
            Assert.That(entry.RequiredSkills, Is.Empty);
        }

        [Test]
        public void A_skill_whose_jobs_have_different_max_levels_takes_the_highest_and_is_logged()
        {
            var skill = Skill(30);
            skill.JobRequirements = "1,10;8,5";

            var entry = EmittedSkill(skill);

            Assert.That(entry.RequiredJobIds, Is.EqualTo(new[] { 1, 8 }));
            Assert.That(entry.MaxLevel, Is.EqualTo(10));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 30 'Skill 30': the jobs have different max levels 10, 5, so the skill takes the max "
                + "level 10",
            }));
        }

        [Test]
        public void An_any_requirement_makes_no_group_and_an_item_requirement_names_the_item()
        {
            var any = Skill(1);
            any.EquipRequirements = ["1,-1", "1,-1", "1,-1"];
            any.ConchRequirements = "-1";
            var named = Skill(2);
            named.EquipRequirements = ["2,1031", "1,-1", "1,22;1,27;"];
            named.ConchRequirements = "-1";

            Convert([any, named]);

            var skills = Emitted<SkillEntry>("skills.json");

            Assert.That(skills[1].RequiredEquipment, Is.Empty);
            Assert.That(skills[2].RequiredEquipment.Select(group => group
                    .Select(match => new Match(match.Slot, match.TypeId, match.ItemId))),
                Is.EqualTo(new[]
                {
                    new[] { new Match(6, null, 1031) },
                    new[] { new Match(2, 22, null), new Match(2, 27, null) },
                }));
            Assert.That(skills[2].RequiredShipPartIds, Is.Empty);
        }

        [Test]
        public void A_sea_life_skill_requires_the_ship_parts_of_its_left_hand_column_and_no_equipment()
        {
            var salvage = Skill(232);
            salvage.FightType = SkillFightType.SeaLife;
            salvage.EquipRequirements = ["2,74;1,3", "1.-1", "1,-1"];
            salvage.ConchRequirements = "5,1,29";

            var entry = EmittedSkill(salvage);

            Assert.That(entry.RequiredShipPartIds, Is.EqualTo(new[] { 74 }));
            Assert.That(entry.RequiredEquipment, Is.Empty, "the server reads no other column for a sea life skill");
        }

        [Test]
        public void A_target_type_of_zero_targets_any_character()
        {
            var skill = Skill(458);
            skill.ApplyTarget = 0;

            Assert.That(EmittedSkill(skill).Target.Type, Is.EqualTo(SkillTargetType.Any));
        }

        [Test]
        public void A_skill_writes_its_png_icon_under_the_icons_folder()
        {
            var png = AddIcon("s0061.png");

            Assert.That(EmittedSkill(InfernoBlast()).IconPath, Is.EqualTo("textures/icons/s0061.png"));
            Assert.That(File.ReadAllBytes(_client.ConvertedTexture("icons", "s0061.png")), Is.EqualTo(png));
        }

        [Test]
        public void A_skill_icon_with_no_source_file_is_reported_with_its_skill()
        {
            EmittedSkill(InfernoBlast());

            Assert.That(_log.Warnings,
                Has.Some.Contains("skillinfo 61 'Inferno Blast': no source file for icon s0061"));
        }

        [Test]
        public void A_hidden_skill_has_no_icon_path()
        {
            var skill = Skill(1);
            skill.Icon = "0";

            Assert.That(EmittedSkill(skill).IconPath, Is.Null);
        }

        [Test]
        public void A_skill_with_no_skill_type_has_no_type_and_is_logged()
        {
            var skill = Skill(42);
            skill.Type = (OpenPKO.Legacy.Tables.Records.SkillType)(-1);

            Assert.That(EmittedSkill(skill).Type, Is.Null);
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 42 'Skill 42': type -1 is no skill type, so the skill has no type",
            }));
        }

        [Test]
        public void A_default_skill_has_the_default_type()
        {
            var skill = Skill(25);
            skill.Type = OpenPKO.Legacy.Tables.Records.SkillType.Inborn;

            Assert.That(EmittedSkill(skill).Type, Is.EqualTo(SkillType.Default));
        }

        [Test]
        public void The_skill_fixes_of_the_original_client_go_into_the_entries_and_each_change_is_logged()
        {
            var locked = Skill(455);
            locked.Phase = 6;

            Convert([Skill(453), locked, Skill(459), Skill(338), Skill(341), Skill(1)]);

            var skills = Emitted<SkillEntry>("skills.json");

            Assert.That(skills[453].IsPlayerUpgradable, Is.False);
            Assert.That(skills[453].ShowsAsUsable, Is.False);
            Assert.That(skills[455].IsPlayerUpgradable, Is.False);
            Assert.That(skills[459].IsPlayerUpgradable, Is.False);
            Assert.That(skills[459].ShowsAsUsable, Is.True);
            Assert.That(skills[338].ShowsAsUsable, Is.True);
            Assert.That(skills[338].IsPlayerUpgradable, Is.True);
            Assert.That(skills[341].ShowsAsUsable, Is.True);
            Assert.That(skills[1].IsPlayerUpgradable, Is.True);
            Assert.That(skills[1].ShowsAsUsable, Is.False);
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 453 'Skill 453': the original client code also stops the player upgrade, "
                + "so the entry does too",
                "skillinfo 459 'Skill 459': the original client code also stops the player upgrade, shows the "
                + "skill as usable, so the entry does too",
                "skillinfo 338 'Skill 338': the original client code also shows the skill as usable, "
                + "so the entry does too",
                "skillinfo 341 'Skill 341': the original client code also shows the skill as usable, "
                + "so the entry does too",
            }));
        }

        [Test]
        public void A_single_target_skill_has_no_area_and_a_splash_skill_has_one()
        {
            var single = Skill(1);
            single.ApplyType = 1;
            single.SetRangeScript = "0";
            var splash = Skill(2);
            splash.ApplyType = 3;
            splash.SetRangeScript = "SkillArea_Circle_Kdzb";

            Convert([single, splash]);

            var skills = Emitted<SkillEntry>("skills.json");

            Assert.That(skills[1].Target.Area, Is.Null);
            Assert.That(skills[2].Target.Area.Kind, Is.EqualTo(SkillAreaKind.Splash));
            Assert.That(skills[2].Target.Area.Shape, Is.Null, "shape 0 is no shape");
            Assert.That(skills[2].Target.Area.Script, Is.EqualTo("SkillArea_Circle_Kdzb"));
        }

        [Test]
        public void The_flag_columns_set_the_ship_upgrade_repeat_and_operation_fields()
        {
            var skill = Skill(40);
            skill.SourceType = SkillSourceType.Boat;
            skill.Phase = 6;
            skill.PlayCount = 1;
            skill.Operations = [1, 2];
            skill.StateId = 43;

            var entry = EmittedSkill(skill);

            Assert.That(entry.IsShipSkill, Is.True);
            Assert.That(entry.IsPlayerUpgradable, Is.False);
            Assert.That(entry.Cast.Repeats, Is.True);
            Assert.That(entry.Cast.Operations, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(entry.Cast.ToggleStateId, Is.EqualTo(43));
        }

        [TestCase(0, 0, 0, HitTrigger.None)]
        [TestCase(1, -1, 0, HitTrigger.Begin)]
        [TestCase(1, 0, 0, HitTrigger.Hit)]
        [TestCase(1, -2, 0, HitTrigger.End)]
        [TestCase(2, 0, 1012, HitTrigger.Projectile)]
        public void The_harm_and_the_target_effect_time_select_the_hit_trigger(int harm, int time, int skyEffect,
            HitTrigger trigger)
        {
            var skill = Skill(1);
            skill.ActionHarm = harm;
            skill.TargetEffectTime = time;
            skill.SkyEffect = skyEffect;
            skill.TargetEffectId = 130;
            skill.HitSound = 80;

            var impact = EmittedSkill(skill).Impact;

            Assert.That(impact.Trigger, Is.EqualTo(trigger));
            Assert.That(impact.EffectId, Is.EqualTo(trigger == HitTrigger.None ? null : 130));
            Assert.That(impact.SoundPath,
                Is.EqualTo(trigger == HitTrigger.None ? null : "music/sound/combat/80.wav"));
        }

        [Test]
        public void A_cast_sound_with_no_musicinfo_row_is_left_out_and_logged()
        {
            var skill = Skill(1);
            skill.AttackSound = 150;

            Assert.That(EmittedSkill(skill).Cast.Sounds, Is.Empty);
            Assert.That(_log.Warnings, Has.One.Contains("skillinfo 1").And.Contains("musicinfo").And.Contains("150"));
        }

        [Test]
        public void A_cast_sound_whose_file_is_not_pcm_is_left_out_and_logged()
        {
            var skill = Skill(1);
            skill.AttackSound = 99;

            Assert.That(EmittedSkill(skill).Cast.Sounds, Is.Empty);
            Assert.That(_log.Warnings,
                Has.One.Contains("skillinfo 1").And.Contains("music/sound/combat/99.wav").And.Contains("not PCM"));
        }

        [Test]
        public void A_hit_sound_whose_file_is_missing_has_no_path_and_is_logged()
        {
            var skill = Skill(1);
            skill.ActionHarm = 1;
            skill.HitSound = 81;

            Assert.That(EmittedSkill(skill).Impact.SoundPath, Is.Null);
            Assert.That(_log.Warnings, Has.One.Contains("skillinfo 1").And.Contains("music/sound/combat/81.wav"));
        }

        [Test]
        public void A_projectile_hit_with_no_projectile_takes_the_pose_trigger_and_is_logged()
        {
            var skill = Skill(94);
            skill.ActionHarm = 2;
            skill.TargetEffectTime = -2;

            Assert.That(EmittedSkill(skill).Impact.Trigger, Is.EqualTo(HitTrigger.End));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 94 'Skill 94': shows the hit at a projectile impact, but has no projectile, so the hit "
                + "shows at the pose trigger End",
            }));
        }

        [Test]
        public void A_cast_key_frame_that_never_matches_in_the_original_plays_at_the_hit_and_is_logged()
        {
            var skill = Skill(278);
            skill.ActionKeyFrame = 7;
            skill.AttackSound = 79;
            skill.ActionEffects = [301];

            var cast = EmittedSkill(skill).Cast;

            Assert.That(cast.Sounds.Single().At, Is.EqualTo(CastEvent.Hit));
            Assert.That(cast.Effects.Single().At, Is.EqualTo(CastEvent.Hit));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skillinfo 278 'Skill 278': cast key frame 7 never matches in the original, so the cast sound and "
                + "the cast effects play at the hit",
            }));
        }

        [Test]
        public void A_cast_effect_of_type_one_scales_to_the_area_and_an_end_frame_plays_at_the_end()
        {
            var skill = Skill(1);
            skill.ActionKeyFrame = -2;
            skill.ActionEffects = [301, 0, 302];
            skill.ActionEffectTypes = [1];
            skill.ActionDummyLinks = [-1];

            var effect = EmittedSkill(skill).Cast.Effects.Single();

            Assert.That(effect.At, Is.EqualTo(CastEvent.End));
            Assert.That(effect.ScaleToArea, Is.True);
            Assert.That(effect.Dummy, Is.Null);
        }

        [Test]
        public void A_sky_effect_from_two_thousand_is_a_projectile_group()
        {
            var skill = Skill(1);
            skill.SkyEffect = 2003;
            skill.SkyEffectActionKeyFrame = -1;
            skill.SkyEffectActionDummyLink = -1;
            skill.SkyEffectItemDummyLink = -1;
            skill.SkySpeed = 800;

            var projectile = EmittedSkill(skill).Cast.Projectile;

            Assert.That(projectile.ProjectileId, Is.Null);
            Assert.That(projectile.ProjectileGroupId, Is.EqualTo(3));
            Assert.That(projectile.At, Is.EqualTo(CastEvent.Begin));
            Assert.That(projectile.Speed, Is.EqualTo(8f));
            Assert.That(projectile.Dummy, Is.Null);
            Assert.That(projectile.ItemDummy, Is.Null);
        }

        [Test]
        public void A_state_writes_every_field_of_the_format_and_no_dropped_column()
        {
            Convert(states: [Thunderstorm()]);

            Assert.That(EmittedJson("skill-states.json"), Is.EqualTo(
                "{\"id\":9,\"name\":\"Thunderstorm\",\"description\":\"Calls a storm\",\"isCancelable\":true,"
                + "\"isHarmful\":false,\"replaceRule\":\"equalOrHigherLevel\",\"addScript\":\"State_X_Add\",\"repeatInterval\":1.0,"
                + "\"removeScript\":\"State_X_Rem\",\"restrictions\":[\"move\",\"attack\",\"skill\",\"trade\","
                + "\"useItem\",\"itemTarget\",\"skillTarget\",\"itemOperations\",\"npcDialog\"],"
                + "\"makesInvincible\":true,\"visibility\":\"hidden\",\"effect\":{\"effectId\":178,\"dummy\":1},"
                + "\"hitEffect\":{\"effectId\":7,\"dummy\":8},\"actionIds\":[11],\"makesDizzy\":true,\"levelIconPaths\":[\"textures/icons/s0234.png\",null,"
                + "\"textures/icons/s0235.png\"],\"chargedEquipSlot\":7,\"areaState\":{\"effectId\":292,"
                + "\"isCenterCellOnly\":false,\"transferTimeScript\":\"State_Xw_Tran\"}}"));
        }

        [Test]
        public void A_state_with_no_values_writes_no_optional_field()
        {
            Convert(states: [State(2)]);

            Assert.That(EmittedJson("skill-states.json"), Is.EqualTo(
                "{\"id\":2,\"name\":\"State 2\",\"isCancelable\":false,\"isHarmful\":false,\"replaceRule\":\"equalOrHigherLevel\","
                + "\"restrictions\":[],\"makesInvincible\":false,\"actionIds\":[],\"makesDizzy\":false,"
                + "\"levelIconPaths\":[]}"), "a repeat interval of -1 runs one time, and a state with no area state "
                                             + "columns is no area state");
        }

        [Test]
        public void A_state_that_stays_visible_on_a_hidden_character_is_revealed()
        {
            var state = State(43);
            state.NoShow = false;

            Assert.That(EmittedState(state).Visibility, Is.EqualTo(StateVisibility.Revealed));
        }

        [Test]
        public void A_state_sent_only_for_the_center_cell_is_an_area_state()
        {
            var state = State(177);
            state.ShowCenterOnly = true;

            var areaState = EmittedState(state).AreaState;

            Assert.That(areaState.IsCenterCellOnly, Is.True);
            Assert.That(areaState.EffectId, Is.Null);
            Assert.That(areaState.TransferTimeScript, Is.Null);
        }

        [Test]
        public void The_state_fixes_of_the_original_client_go_into_the_entries_and_each_change_is_logged()
        {
            var algae = State(87);
            algae.CanMove = false;
            algae.CanMagicSkill = false;
            var frost = State(96);
            frost.CanMove = false;
            frost.CanGeneralSkill = false;
            frost.CanMagicSkill = false;
            frost.CanTrade = false;
            frost.CanUseItem = false;
            frost.HitEffect = 7;
            frost.HitEffectDummy = -1;
            var shadowSlash = State(45);
            shadowSlash.CanMove = false;
            shadowSlash.CanGeneralSkill = false;
            shadowSlash.CanMagicSkill = false;
            shadowSlash.CanTrade = false;
            shadowSlash.CanUseItem = false;

            Convert(states: [algae, frost, shadowSlash, State(1)]);

            var states = Emitted<SkillStateEntry>("skill-states.json");
            var stun = new[]
            {
                StateRestriction.Move, StateRestriction.Attack, StateRestriction.Skill, StateRestriction.Trade,
                StateRestriction.UseItem,
            };

            Assert.That(states[87].Restrictions, Is.EqualTo(stun));
            Assert.That(states[87].Visibility, Is.Null);
            Assert.That(states[87].MakesDizzy, Is.False);
            Assert.That(states[96].Restrictions, Is.EqualTo(stun));
            Assert.That(states[96].Visibility, Is.EqualTo(StateVisibility.Hidden));
            Assert.That(states[96].MakesDizzy, Is.True);
            Assert.That(states[96].HitEffect.EffectId, Is.EqualTo(7));
            Assert.That(states[96].HitEffect.Dummy, Is.Null);
            Assert.That(states[45].Restrictions, Is.EqualTo(stun));
            Assert.That(states[1].Restrictions, Is.Empty);
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "skilleff 87 'State 87': the original client code also blocks Attack, Trade, UseItem, "
                + "so the entry does too",
                "skilleff 96 'State 96': the original client code also hides the character, makes the character "
                + "dizzy, so the entry does too",
            }));
        }

        [Test]
        public void A_state_of_the_harmful_id_list_is_harmful_and_any_other_state_is_not()
        {
            Convert(states: [State(39), State(45), State(29), State(5)]);

            var states = Emitted<SkillStateEntry>("skill-states.json");

            Assert.That(states[39].IsHarmful, Is.True);
            Assert.That(states[45].IsHarmful, Is.True);
            Assert.That(states[29].IsHarmful, Is.False);
            Assert.That(states[5].IsHarmful, Is.False);
        }

        [Test]
        public void A_state_writes_its_level_icons_under_the_icons_folder()
        {
            var png = AddIcon("luck01.png");
            AddIcon("luck02.png");
            var state = State(49);
            state.LevelIcons = ["luck01", "luck02", "0"];

            Assert.That(EmittedState(state).LevelIconPaths,
                Is.EqualTo(new[] { "textures/icons/luck01.png", "textures/icons/luck02.png" }));
            Assert.That(File.ReadAllBytes(_client.ConvertedTexture("icons", "luck01.png")), Is.EqualTo(png));
            Assert.That(File.Exists(_client.ConvertedTexture("icons", "luck02.png")), Is.True);
        }

        [Test]
        public void A_long_state_icon_name_keeps_its_full_name()
        {
            AddIcon("kissofthefrost.png");
            var state = State(93);
            state.LevelIcons = ["kissofthefrost", "0"];

            Assert.That(EmittedState(state).LevelIconPaths, Is.EqualTo(new[] { "textures/icons/kissofthefrost.png" }));
            Assert.That(File.Exists(_client.ConvertedTexture("icons", "kissofthefrost.png")), Is.True);
        }

        [Test]
        public void A_state_icon_with_no_source_file_is_reported_with_its_state()
        {
            var state = State(4);
            state.Name = "Poisoned";
            state.LevelIcons = ["e0012"];

            EmittedState(state);

            Assert.That(_log.Warnings,
                Has.Some.Contains("skilleff 4 'Poisoned': no source file for icon e0012"));
        }

        [Test]
        public void An_attack_action_with_no_key_frame_is_logged_and_a_waiting_clip_is_not()
        {
            var monster = new CharacterInfoRecord
            {
                Id = 103, Name = "Forest Spirit", ModalType = CharacterModalType.Other,
                ControlType = CharacterControlType.Monster, Model = 110, ActionId = 12,
            };
            using var actions = new MemoryStream(Encoding.ASCII.GetBytes(
                "12\n\t1\t0\t10\n\t7\t11\t20\n\t8\t21\t30\t25\n\t13\t0\t10\n\t16\t31\t40\n"));
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([monster]), null, null,
                CharacterActionTable.Read(actions));

            new TableConverter(_client.Settings(), tables).ConvertAll().Single(result => result.Name == "rigs");

            Assert.That(_log.Warnings.Where(warning => warning.StartsWith("rig ")), Is.EqualTo(new[]
            {
                "rig 12: attack clip '07_attack' of actions 7 has no key frame, so its hit shows at the pose end",
            }));
        }
    }
}
