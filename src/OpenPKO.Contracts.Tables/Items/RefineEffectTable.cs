using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Items
{
    public class RefineEffectTable : Table<RefineEffectEntry>
    {
        public const string Path = "tables/refine-effects.json";

        public RefineEffectTable(IEnumerable<RefineEffectEntry> entries) : base(entries)
        {
        }
    }
}
