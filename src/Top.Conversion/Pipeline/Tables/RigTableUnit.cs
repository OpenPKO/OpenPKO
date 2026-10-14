using System.Collections.Generic;
using System.Linq;
using Top.Contracts.Tables;
using Top.Contracts.Tables.Rigs;
using Top.Legacy.Tables.Custom;
using Top.Legacy.Tables.Records;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps the action sets characterinfo rows play to rig entries, one for
    /// each rig id. A player rig has the skeleton of its model and plays the
    /// clips of its <see cref="RigClipSet"/>, a file each. A creature, a boat
    /// or a tower rig has no skeleton and no stances, and its clips name no
    /// file, as they are in the glb that drives the body.
    /// </summary>
    public class RigTableUnit(ClientTables tables) : ITableUnit
    {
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

            return new RigEntry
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
            };
        }

        private RigEntry CreateStancelessEntry(int rigId)
        {
            var clipSet = RigClipSet.DecodeWithoutStances(rigId, tables.ActionsFor(rigId) ?? []);

            return new RigEntry
            {
                Id = rigId,
                Clips = clipSet.Clips.Select(clip => new RigClip { Name = clip.Name }).ToArray(),
                Actions = clipSet.Actions
                    .Select(action => new RigAction { Id = action.Id, Clip = action.Clip, Events = action.Events })
                    .ToArray(),
            };
        }
    }
}
