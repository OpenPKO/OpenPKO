using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Quests
{
    public class QuestTable : Table<QuestEntry>
    {
        public const string Path = "tables/quests.json";

        public QuestTable(IEnumerable<QuestEntry> entries) : base(entries)
        {
        }
    }
}
