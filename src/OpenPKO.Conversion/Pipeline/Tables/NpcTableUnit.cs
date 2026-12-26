using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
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
