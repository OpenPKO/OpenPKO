using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class EffectTable : Table<EffectEntry>
    {
        public const string Path = "tables/effects.json";

        public EffectTable(IEnumerable<EffectEntry> entries) : base(entries)
        {
        }
    }
}
