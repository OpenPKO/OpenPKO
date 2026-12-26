using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemPrefixTable : Table<ItemPrefixEntry>
    {
        public const string Path = "tables/item-prefixes.json";

        public ItemPrefixTable(IEnumerable<ItemPrefixEntry> entries) : base(entries)
        {
        }
    }
}
