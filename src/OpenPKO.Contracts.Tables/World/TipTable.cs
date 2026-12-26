using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.World
{
    public class TipTable : Table<TipEntry>
    {
        public const string Path = "tables/tips.json";

        public TipTable(IEnumerable<TipEntry> entries) : base(entries)
        {
        }
    }
}
