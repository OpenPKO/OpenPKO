using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps the action sets characterinfo rows play to rig entries, one for
    /// each rig id. A player rig has the skeleton of its model and plays the
    /// clips of its <see cref="RigClipSet"/>, a file each. A creature, a ship
    /// or a tower rig has no skeleton and no stances, and its clips name no
    /// file, as they are in the glb that drives the body.
    /// </summary>
    public class RigTableUnit(ClientTables tables) : ITableUnit
    {
        // The arrows of the dock (Landing Sign) dart in for 25 frames and drift back for 50. The port plays both
        // ways in equal times, so the loop has no jerk.
        private static readonly IReadOnlyDictionary<int, float> TurnTimes = new Dictionary<int, float>
        {
            [304] = 25f / AnimationRate.FramesPerSecond,
        };

        private const int WaitingAction = 1;

        private const int FirstAttackAction = 7;

        private const int LastAttackAction = 15;

        public string Name => "rigs";

        public string Path => RigTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            if (tables.Actions == null)
            {
                return null;
            }

            return tables.Characters?
                .GroupBy(tables.SelectRigId)
                .OrderBy(rows => rows.Key)
                .Select(rows => rows.First() is { ModalType: CharacterModalType.MainCharacter } row
                    ? CreatePlayerEntry(rows.Key, row.Model)
                    : CreateStancelessEntry(rows.Key));
        }

        private RigEntry CreatePlayerEntry(int rigId, int model)
        {
            var rigName = $"{model:D4}";
            var clipSet = RigClipSet.Decode(rigName, tables.ActionsFor(rigId) ?? []);

            return WithAttackKeyFramesChecked(new RigEntry
            {
                Id = rigId,
                SkeletonPath = OutputPaths.RigContentPath(rigName),
                Clips = clipSet.Clips
                    .Select(clip => new RigClip
                    {
                        Name = clip.Name, FilePath = OutputPaths.ClipContentPath(rigName, clip.Name),
                    })
                    .ToArray(),
                Actions = clipSet.Actions
                    .Select(action => new RigAction
                    {
                        Id = action.Id, Stance = action.Stance, Clip = action.Clip, Events = action.Events,
                    })
                    .ToArray(),
            });
        }

        private static float? FindTurnTime(int rigId)
        {
            return TurnTimes.TryGetValue(rigId, out var turnTime) ? turnTime : null;
        }

        private RigEntry CreateStancelessEntry(int rigId)
        {
            var clipSet = RigClipSet.DecodeWithoutStances(rigId, tables.ActionsFor(rigId) ?? []);

            return WithAttackKeyFramesChecked(new RigEntry
            {
                Id = rigId,
                Clips = clipSet.Clips
                    .Select(clip => new RigClip { Name = clip.Name, TurnTime = FindTurnTime(rigId) })
                    .ToArray(),
                Actions = clipSet.Actions
                    .Select(action => new RigAction { Id = action.Id, Clip = action.Clip, Events = action.Events })
                    .ToArray(),
            });
        }

        private static RigEntry WithAttackKeyFramesChecked(RigEntry rig)
        {
            var waitingClips = rig.Actions.Where(action => action.Id == WaitingAction).Select(action => action.Clip)
                .ToHashSet();
            var silentClips = rig.Actions
                .Where(action => action.Id is >= FirstAttackAction and <= LastAttackAction
                                 && !waitingClips.Contains(action.Clip)
                                 && !(action.Events ?? []).Any(animationEvent =>
                                     animationEvent.Name == AnimationEvent.Hit))
                .GroupBy(action => action.Clip);

            foreach (var clip in silentClips)
            {
                var actionIds = string.Join(", ", clip.Select(action => action.Id).Distinct());

                Log.Warning($"rig {rig.Id}: attack clip '{clip.Key}' of actions {actionIds} has no key frame, " +
                            "so its hit shows at the pose end");
            }

            return rig;
        }
    }
}
