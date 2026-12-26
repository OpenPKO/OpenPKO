using System.Collections.Generic;
using System.Linq;
using Top.Contracts.Tables;
using Top.Contracts.Tables.World;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps the name table texts of filter.clu to name filter entries numbered by script order.
    /// </summary>
    public class NameFilterTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "name-filter";

        public string Path => NameFilterTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.NameFilter?.NameTexts.Select((text, index) =>
                new NameFilterEntry { Id = index + 1, Text = text });
        }
    }
}
