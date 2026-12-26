using System.Collections.Generic;
using System.Linq;
using Top.Contracts.Tables;
using Top.Contracts.Tables.World;
using Top.Legacy.Tables.Records;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps areaset rows to area entries.
    /// </summary>
    public class AreaTableUnit(ClientTables tables, SoundFileLookup sounds) : ITableUnit
    {
        public string Name => "areas";

        public string Path => AreaTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Areas?.Select(Entry);
        }

        private AreaEntry Entry(AreaRecord row)
        {
            return new AreaEntry
            {
                Id = row.Id,
                Name = string.IsNullOrEmpty(row.Name) ? null : row.Name,
                Kind = row.IsCity ? AreaKind.City : AreaKind.Field,
                MusicPath = sounds.Find(row.Music, $"areaset {row.Id}", "the area has no music"),
            };
        }
    }
}
