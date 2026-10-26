using System.Collections.Generic;
using System.Linq;
using Top.Contracts;
using Top.Contracts.Tables;
using Top.Contracts.Tables.World;
using Top.Legacy.Tables.Records;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps npclist rows to NPC entries: the name and the position of each NPC and the name of the map that it
    /// stands on.
    /// </summary>
    public class NpcTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "npcs";

        public string Path => NpcTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Npcs?.Select(Entry);
        }

        private static NpcEntry Entry(NpcListRecord row)
        {
            return new NpcEntry
            {
                Id = row.Id,
                Name = row.Name,
                Position = new Float2(row.X, row.Y),
                MapName = row.MapName,
            };
        }
    }
}
