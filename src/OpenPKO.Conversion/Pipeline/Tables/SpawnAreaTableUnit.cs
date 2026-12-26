using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps monsterinfo rows to spawn area entries: the corners, the monsters and the map of each area. The monster
    /// list ends at the first id 0, as the big map of the original reads it (UIMinimapForm.cpp).
    /// </summary>
    public class SpawnAreaTableUnit(ClientTables tables) : ITableUnit
    {
        private const int NoMonster = 0;

        public string Name => "spawn-areas";

        public string Path => SpawnAreaTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.SpawnAreas?.Select(Entry);
        }

        private static SpawnAreaEntry Entry(MonsterInfoRecord row)
        {
            return new SpawnAreaEntry
            {
                Id = row.Id,
                Start = new Float2(row.StartX, row.StartY),
                End = new Float2(row.EndX, row.EndY),
                MonsterIds = row.MonsterIds.TakeWhile(id => id != NoMonster).ToArray(),
                MapName = row.MapName,
            };
        }
    }
}
