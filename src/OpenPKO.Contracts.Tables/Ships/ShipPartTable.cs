using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Ships
{
    public class ShipPartTable : Table<ShipPartEntry>
    {
        public const string Path = "tables/ship-parts.json";

        public ShipPartTable(IEnumerable<ShipPartEntry> entries) : base(entries)
        {
        }
    }
}
