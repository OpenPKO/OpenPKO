using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    public class SkillStateTableUnit(ClientTables tables, IconWriter icons) : ITableUnit
    {
        private const string NoText = "0";

        private const string IconExtension = ".png";

        private const int RunsOneTime = 0;

        private const int NoDummy = -1;

        private const int NoSlot = -1;

        private static readonly StateRestriction[] Stun =
        [
            StateRestriction.Move, StateRestriction.Attack, StateRestriction.Skill, StateRestriction.Trade,
            StateRestriction.UseItem,
        ];

        private static readonly HashSet<int> HarmfulIds =
        [
            1, 3, 4, 7, 11, 12, 13, 14, 15, 22, 39, 45, 68, 81, 87, 89, 91, 93, 116, 117, 125, 126, 159, 160, 162, 163,
            176, 177, 178, 179, 183, 184, 188, 189,
        ];

        private static readonly Dictionary<int, StateFix> Fixes = new()
        {
            [87] = new StateFix(Stun, false),
            [96] = new StateFix(Stun, true),
            [159] = new StateFix(Stun, true),
        };

        public string Name => "skill-states";

        public string Path => SkillStateTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.SkillStates?.Select(Entry);
        }

        private SkillStateEntry Entry(SkillEffectRecord row)
        {
            var entry = new SkillStateEntry
            {
                Id = row.Id,
                Name = row.Name,
                Description = Text(row.Description),
                IsCancelable = row.CanCancel,
                IsHarmful = HarmfulIds.Contains(row.Id),
                ReplaceRule = (StateReplaceRule)row.AddType,
                AddScript = Text(row.AddStateScript),
                RepeatInterval = row.Frequency >= RunsOneTime ? row.Frequency : null,
                RemoveScript = Text(row.RemoveStateScript),
                Restrictions = SelectRestrictions(row),
                MakesInvincible = !row.Unbeatable,
                Visibility = !row.NoHide ? StateVisibility.Hidden : !row.NoShow ? StateVisibility.Revealed : null,
                Effect = row.Effect > 0
                    ? new StateEffect
                    {
                        EffectId = row.Effect, Dummy = row.EffectDummy != NoDummy ? row.EffectDummy : null,
                    }
                    : null,
                HitEffect = row.HitEffect > 0
                    ? new StateEffect
                    {
                        EffectId = row.HitEffect, Dummy = row.HitEffectDummy != NoDummy ? row.HitEffectDummy : null,
                    }
                    : null,
                ActionIds = (row.ActBehaviors ?? []).Where(action => action != 0).ToArray(),
                MakesDizzy = row.ShowDizzy,
                LevelIconPaths = SelectLevelIconPaths(row),
                ChargedEquipSlot = row.ChargeLink != NoSlot ? row.ChargeLink : null,
                AreaState = SelectAreaState(row),
            };

            if (Fixes.TryGetValue(row.Id, out var fix))
            {
                ApplyFix(entry, fix);
            }

            return entry;
        }

        private static string Text(string value)
        {
            return string.IsNullOrEmpty(value) || value == NoText ? null : value;
        }

        private static StateRestriction[] SelectRestrictions(SkillEffectRecord row)
        {
            var allowed = new Dictionary<StateRestriction, bool>
            {
                [StateRestriction.Move] = row.CanMove,
                [StateRestriction.Attack] = row.CanGeneralSkill,
                [StateRestriction.Skill] = row.CanMagicSkill,
                [StateRestriction.Trade] = row.CanTrade,
                [StateRestriction.UseItem] = row.CanUseItem,
                [StateRestriction.ItemTarget] = row.CanBeItemTarget,
                [StateRestriction.SkillTarget] = row.CanBeSkillTarget,
                [StateRestriction.ItemOperations] = row.CanOperateItems,
                [StateRestriction.NpcDialog] = row.CanTalkToNpc,
            };

            return allowed.Where(restriction => !restriction.Value).Select(restriction => restriction.Key).ToArray();
        }

        private string[] SelectLevelIconPaths(SkillEffectRecord row)
        {
            var paths = (row.LevelIcons ?? [])
                .Select(icon => Text(icon) is { } name
                    ? icons.Write(name + IconExtension, $"skilleff {row.Id} '{row.Name}'")
                    : null)
                .ToList();

            while (paths.Count > 0 && paths[^1] == null)
            {
                paths.RemoveAt(paths.Count - 1);
            }

            return paths.ToArray();
        }

        private static AreaState SelectAreaState(SkillEffectRecord row)
        {
            var transferTimeScript = Text(row.OnTransferScript);

            if (transferTimeScript == null && row.AreaEffect == 0 && !row.ShowCenterOnly)
            {
                return null;
            }

            return new AreaState
            {
                EffectId = row.AreaEffect != 0 ? row.AreaEffect : null,
                IsCenterCellOnly = row.ShowCenterOnly,
                TransferTimeScript = transferTimeScript,
            };
        }

        private static void ApplyFix(SkillStateEntry entry, StateFix fix)
        {
            var changes = new List<string>();
            var blocked = fix.Restrictions.Except(entry.Restrictions).ToArray();

            if (blocked.Length > 0)
            {
                entry.Restrictions = entry.Restrictions.Union(blocked).OrderBy(restriction => restriction).ToArray();
                changes.Add($"blocks {string.Join(", ", blocked)}");
            }

            if (fix.HidesAndMakesDizzy && entry.Visibility != StateVisibility.Hidden)
            {
                entry.Visibility = StateVisibility.Hidden;
                changes.Add("hides the character");
            }

            if (fix.HidesAndMakesDizzy && !entry.MakesDizzy)
            {
                entry.MakesDizzy = true;
                changes.Add("makes the character dizzy");
            }

            if (changes.Count > 0)
            {
                Log.Warning($"skilleff {entry.Id} '{entry.Name}': the original client code also " +
                            $"{string.Join(", ", changes)}, so the entry does too");
            }
        }

        private record StateFix(StateRestriction[] Restrictions, bool HidesAndMakesDizzy);
    }
}
