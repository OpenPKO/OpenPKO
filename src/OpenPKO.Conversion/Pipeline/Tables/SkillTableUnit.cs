using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Legacy.Text;
using OpenPKO.Logging;
using Original = OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    public class SkillTableUnit(ClientTables tables, IconWriter icons, SoundFileLookup sounds) : ITableUnit
    {
        private const float CentimetresPerMetre = 100f;

        private const float MillisecondsPerSecond = 1000f;

        private const string NoText = "0";

        private const int MinimumIconLength = 2;

        private const int NotManualPhase = 6;

        private const int Repeating = 1;

        private const int AnyId = -1;

        private const int NoDummy = -1;

        private const int NoOperation = 0;

        private const int TypeMatch = 1;

        private const int ItemMatch = 2;

        private const int LeftHandSlot = 6;

        private const int RightHandSlot = 9;

        private const int BodySlot = 2;

        private const int BeginFrame = -1;

        private const int EndFrame = -2;

        private const int ScaledEffectType = 1;

        private const int NoHarm = 0;

        private const int ProjectileHarm = 2;

        private static readonly int[] HandSlots = [LeftHandSlot, RightHandSlot, BodySlot];

        private static readonly HashSet<int> NotUpgradableIds = [453, 454, 455, 456, 457, 458, 459];

        private static readonly HashSet<int> UsableShownIds = [338, 339, 340, 341, 459];

        private static readonly Regex ScriptName = new Regex(@"^[A-Za-z_]\w*$");

        private static readonly Regex Number = new Regex(@"^-?\d+$");

        public string Name => "skills";

        public string Path => SkillTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Skills?.Select(Entry);
        }

        private SkillEntry Entry(Original.SkillInfoRecord row)
        {
            var entry = Convert(row);

            ApplyFix(row, entry);

            return entry;
        }

        private static void ApplyFix(Original.SkillInfoRecord row, SkillEntry entry)
        {
            var changes = new List<string>();

            if (NotUpgradableIds.Contains(entry.Id) && entry.IsPlayerUpgradable)
            {
                entry.IsPlayerUpgradable = false;
                changes.Add("stops the player upgrade");
            }

            if (UsableShownIds.Contains(entry.Id) && !entry.ShowsAsUsable)
            {
                entry.ShowsAsUsable = true;
                changes.Add("shows the skill as usable");
            }

            if (changes.Count > 0)
            {
                Log.Warning($"{Context(row)}: the original client code also {string.Join(", ", changes)}, " +
                            "so the entry does too");
            }
        }

        private SkillEntry Convert(Original.SkillInfoRecord row)
        {
            var jobs = ReadJobs(row);
            var castAt = SelectCastEvent(row);
            var projectile = SelectProjectile(row);
            var trigger = SelectTrigger(row, projectile != null);

            return new SkillEntry
            {
                Id = row.Id,
                Name = row.Name,
                IconPath = row.Icon is { Length: >= MinimumIconLength }
                    ? icons.Write(row.Icon, Context(row))
                    : null,
                Hint = new SkillHint
                {
                    Description = Text(row.DescribeHint), Effect = Text(row.EffectHint), Cost = Text(row.ExpendHint),
                },
                Category = (SkillCategory)row.FightType,
                Type = SelectType(row),
                IsHelpful = row.Helpful,
                RequiredJobIds = jobs.Where(job => job.Id != AnyId).Select(job => job.Id).ToArray(),
                RequiredSkills = ReadPairs(row.PrerequisiteSkills)
                    .Where(pair => pair[0] != AnyId)
                    .ToDictionary(pair => pair[0], pair => pair.ElementAtOrDefault(1)),
                RequiredEquipment = row.FightType == Original.SkillFightType.SeaLife
                    ? []
                    : SelectRequiredEquipment(row),
                RequiredShipPartIds = row.FightType == Original.SkillFightType.SeaLife
                    ? SelectRequiredShipPartIds(row)
                    : [],
                IsShipSkill = row.SourceType == Original.SkillSourceType.Boat,
                MaxLevel = SelectMaxLevel(row, jobs),
                SkillPointCost = row.PointExpend,
                IsPlayerUpgradable = row.Phase != NotManualPhase,
                EnableScript = Text(row.ActiveScript),
                DisableScript = Text(row.InactiveScript),
                Target = new SkillTarget
                {
                    Type = Enum.IsDefined((SkillTargetType)row.ApplyTarget) ? (SkillTargetType)row.ApplyTarget : null,
                    Terrain = (SkillTerrain)row.TargetHabitat,
                    Distance = row.ApplyDistance / CentimetresPerMetre,
                    Area = SelectArea(row),
                },
                Cast = new SkillCast
                {
                    SpCost = ReadLevelValue(row, "SP cost", row.UseSpScript, 1f),
                    EnergyCost = ReadLevelValue(row, "energy cost", row.UseEnergyScript, 1f),
                    Cooldown = SelectCooldown(row),
                    Repeats = row.PlayCount == Repeating,
                    Operations = (row.Operations ?? []).Where(operation => operation != NoOperation).ToArray(),
                    ToggleStateId = row.StateId,
                    Script = Text(row.UseScript),
                    ActionIds = (row.ActionPoses ?? []).Where(action => action > 0).ToArray(),
                    PicksRandomAction = row.RandomPose,
                    Sounds = SelectCastSounds(row, castAt),
                    Effects = SelectCastEffects(row, castAt),
                    Projectile = projectile,
                },
                Impact = new SkillImpact
                {
                    Trigger = trigger,
                    Script = Text(row.EffectScript),
                    TargetDummy = Dummy(row.TargetDummyLink),
                    EffectId = trigger != HitTrigger.None && row.TargetEffectId > 0 ? row.TargetEffectId : null,
                    SoundPath = trigger != HitTrigger.None
                        ? sounds.Find(row.HitSound, Context(row), "the skill has no hit sound")
                        : null,
                    GroundEffectId = row.AgroundEffectId > 0 ? row.AgroundEffectId : null,
                    WaterEffectId = row.WaterEffectId > 0 ? row.WaterEffectId : null,
                },
            };
        }

        private static string Context(Original.SkillInfoRecord row)
        {
            return $"skillinfo {row.Id} '{row.Name}'";
        }

        private static string Text(string value)
        {
            return string.IsNullOrEmpty(value) || value == NoText ? null : value;
        }

        private static int? Dummy(int dummy)
        {
            return dummy != NoDummy ? dummy : null;
        }

        private static SkillType? SelectType(Original.SkillInfoRecord row)
        {
            if (Enum.IsDefined((SkillType)row.Type))
            {
                return (SkillType)row.Type;
            }

            Log.Warning($"{Context(row)}: type {(int)row.Type} is no skill type, so the skill has no type");

            return null;
        }

        private static List<int[]> ReadPairs(string text)
        {
            return (text ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(pair => pair.Split(',').Select(CText.Atoi).ToArray())
                .ToList();
        }

        private static List<Job> ReadJobs(Original.SkillInfoRecord row)
        {
            return ReadPairs(row.JobRequirements)
                .Select(pair => new Job(pair[0], pair.ElementAtOrDefault(1)))
                .ToList();
        }

        private static int SelectMaxLevel(Original.SkillInfoRecord row, List<Job> jobs)
        {
            var levels = jobs.Select(job => job.MaxLevel).Distinct().ToArray();

            if (levels.Length > 1)
            {
                Log.Warning($"{Context(row)}: the jobs have different max levels {string.Join(", ", levels)}, " +
                            $"so the skill takes the max level {levels.Max()}");
            }

            return levels.Length > 0 ? levels.Max() : 0;
        }

        private static EquipmentMatch[][] SelectRequiredEquipment(Original.SkillInfoRecord row)
        {
            var groups = new List<EquipmentMatch[]>();

            for (var hand = 0; hand < HandSlots.Length; hand++)
            {
                var pairs = ReadPairs(row.EquipRequirements?.ElementAtOrDefault(hand));

                if (pairs.Count > 0 && !pairs.Any(pair => pair[0] == TypeMatch && pair.ElementAtOrDefault(1) == AnyId))
                {
                    groups.Add(pairs
                        .Select(pair => Match(HandSlots[hand], pair[0], pair.ElementAtOrDefault(1)))
                        .ToArray());
                }
            }

            var conch = ReadPairs(row.ConchRequirements);

            if (conch.Count > 0 && !conch.Any(triple => triple[0] == AnyId))
            {
                groups.Add(conch
                    .Select(triple => Match(triple[0], triple.ElementAtOrDefault(1), triple.ElementAtOrDefault(2)))
                    .ToArray());
            }

            return groups.ToArray();
        }

        private static int[] SelectRequiredShipPartIds(Original.SkillInfoRecord row)
        {
            return ReadPairs(row.EquipRequirements?.ElementAtOrDefault(0))
                .Where(pair => pair[0] == ItemMatch)
                .Select(pair => pair.ElementAtOrDefault(1))
                .ToArray();
        }

        private static EquipmentMatch Match(int slot, int kind, int value)
        {
            return new EquipmentMatch
            {
                Slot = slot,
                TypeId = kind == TypeMatch ? value : null,
                ItemId = kind == ItemMatch ? value : null,
            };
        }

        private static SkillArea SelectArea(Original.SkillInfoRecord row)
        {
            if (!Enum.IsDefined((SkillAreaKind)row.ApplyType))
            {
                return null;
            }

            return new SkillArea
            {
                Kind = (SkillAreaKind)row.ApplyType,
                Shape = Enum.IsDefined((SkillAreaShape)row.RangeShape) ? (SkillAreaShape)row.RangeShape : null,
                Radius = row.Radius / CentimetresPerMetre,
                Angle = row.Angle,
                Script = Text(row.SetRangeScript),
                StateScript = Text(row.RangeStateScript),
            };
        }

        private static LevelValue ReadLevelValue(Original.SkillInfoRecord row, string column, string text,
            float valuesPerUnit)
        {
            if (Text(text) == null)
            {
                return new LevelValue();
            }

            if (ScriptName.IsMatch(text))
            {
                return new LevelValue { Script = text };
            }

            var value = CText.Atoi(text);

            if (!Number.IsMatch(text))
            {
                Log.Warning($"{Context(row)}: {column} '{text}' is no number and no Lua name, " +
                            $"so it takes {value} as the original server does");
            }

            return new LevelValue { Number = value / valuesPerUnit };
        }

        private static LevelValue SelectCooldown(Original.SkillInfoRecord row)
        {
            var cooldown = ReadLevelValue(row, "cooldown", row.CooldownScript, MillisecondsPerSecond);

            return cooldown is { Script: null, Number: 0f } ? null : cooldown;
        }

        private CastSound[] SelectCastSounds(Original.SkillInfoRecord row, CastEvent at)
        {
            var path = sounds.Find(row.AttackSound, Context(row), "the skill has no cast sound");

            return path != null ? [new CastSound { At = at, Path = path }] : [];
        }

        private static CastEvent SelectCastEvent(Original.SkillInfoRecord row)
        {
            if (row.ActionKeyFrame > 0)
            {
                Log.Warning($"{Context(row)}: cast key frame {row.ActionKeyFrame} never matches in the original, " +
                            "so the cast sound and the cast effects play at the hit");
            }

            return ToCastEvent(row.ActionKeyFrame);
        }

        private static CastEvent ToCastEvent(int frame)
        {
            return frame switch
            {
                BeginFrame => CastEvent.Begin,
                EndFrame => CastEvent.End,
                _ => CastEvent.Hit,
            };
        }

        private static CastEffect[] SelectCastEffects(Original.SkillInfoRecord row, CastEvent at)
        {
            var effects = (row.ActionEffects ?? [])
                .TakeWhile(effectId => effectId > 0)
                .Select((effectId, index) => new CastEffect
                {
                    At = at,
                    EffectId = effectId,
                    Dummy = Dummy(row.ActionDummyLinks?.ElementAtOrDefault(index) ?? NoDummy),
                    ScaleToArea = row.ActionEffectTypes?.ElementAtOrDefault(index) == ScaledEffectType ? true : null,
                })
                .ToList();

            foreach (var itemEffect in new[] { row.ItemEffect1, row.ItemEffect2 })
            {
                if (itemEffect is [> 0 and var effectId, ..])
                {
                    effects.Add(new CastEffect
                    {
                        At = ToCastEvent(itemEffect.ElementAtOrDefault(1)),
                        EffectId = effectId,
                        ItemDummy = Dummy(row.ItemDummyLink),
                    });
                }
            }

            return effects.ToArray();
        }

        private static CastProjectile SelectProjectile(Original.SkillInfoRecord row)
        {
            if (row.SkyEffect < ProjectileTableUnit.FirstProjectileSkyEffect)
            {
                return null;
            }

            var isGroup = row.SkyEffect >= ProjectileTableUnit.FirstGroupSkyEffect;

            return new CastProjectile
            {
                At = ToCastEvent(row.SkyEffectActionKeyFrame),
                ProjectileId = isGroup ? null : row.SkyEffect - ProjectileTableUnit.FirstProjectileSkyEffect,
                ProjectileGroupId = isGroup ? row.SkyEffect - ProjectileTableUnit.FirstGroupSkyEffect : null,
                Speed = row.SkySpeed / CentimetresPerMetre,
                Dummy = Dummy(row.SkyEffectActionDummyLink),
                ItemDummy = Dummy(row.SkyEffectItemDummyLink),
            };
        }

        private static HitTrigger SelectTrigger(Original.SkillInfoRecord row, bool hasProjectile)
        {
            if (row.ActionHarm == NoHarm)
            {
                return HitTrigger.None;
            }

            if (row.ActionHarm != ProjectileHarm)
            {
                return ToPoseTrigger(row.TargetEffectTime);
            }

            if (hasProjectile)
            {
                return HitTrigger.Projectile;
            }

            var trigger = ToPoseTrigger(row.TargetEffectTime);

            Log.Warning($"{Context(row)}: shows the hit at a projectile impact, but has no projectile, " +
                        $"so the hit shows at the pose trigger {trigger}");

            return trigger;
        }

        private static HitTrigger ToPoseTrigger(int frame)
        {
            return ToCastEvent(frame) switch
            {
                CastEvent.Begin => HitTrigger.Begin,
                CastEvent.End => HitTrigger.End,
                _ => HitTrigger.Hit,
            };
        }

        private record Job(int Id, int MaxLevel);
    }
}
