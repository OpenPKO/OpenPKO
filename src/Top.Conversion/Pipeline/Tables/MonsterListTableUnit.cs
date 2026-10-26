using System.Collections.Generic;
using System.Linq;
using Top.Contracts;
using Top.Contracts.Tables;
using Top.Contracts.Tables.World;
using Top.Legacy.Tables.Records;

namespace Top.Conversion.Pipeline.Tables
{
    public class MonsterListTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "monster-list";

        public string Path => MonsterListTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.MonsterList?.Select(Entry);
        }

        private static MonsterListEntry Entry(MonsterListRecord row)
        {
            return new MonsterListEntry
            {
                Id = row.Id,
                Name = row.Name,
                Level = row.Level,
                Position = new Float2(row.X, row.Y),
                MapName = row.MapName,
            };
        }
    }
}
