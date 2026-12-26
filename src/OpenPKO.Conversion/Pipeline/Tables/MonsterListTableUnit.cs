using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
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
