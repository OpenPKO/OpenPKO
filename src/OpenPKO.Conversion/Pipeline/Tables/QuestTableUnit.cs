using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Quests;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps the quest names of missioninfo.lua to quest entries: the name and
    /// the quest log group of each quest id. A group the client does not know
    /// is reported and becomes a normal quest.
    /// </summary>
    public class QuestTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "quests";

        public string Path => QuestTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.QuestNames?.Missions.Select(Entry);
        }

        private static QuestEntry Entry(MissionInfo mission)
        {
            return new QuestEntry
            {
                Id = mission.Id,
                Name = mission.Name,
                Kind = SelectKind(mission),
            };
        }

        private static QuestKind SelectKind(MissionInfo mission)
        {
            if (Enum.IsDefined(typeof(QuestKind), mission.Kind))
            {
                return (QuestKind)mission.Kind;
            }

            Log.Warning($"quest {mission.Id} '{mission.Name}': group {mission.Kind} is not known, "
                        + "the quest is a normal quest");

            return QuestKind.Normal;
        }
    }
}
