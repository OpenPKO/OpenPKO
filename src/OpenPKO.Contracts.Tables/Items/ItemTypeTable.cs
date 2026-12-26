using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemTypeTable : Table<ItemTypeEntry>
    {
        public const string Path = "tables/item-types.json";

        public ItemTypeTable(IEnumerable<ItemTypeEntry> entries) : base(entries)
        {
        }
    }
}
