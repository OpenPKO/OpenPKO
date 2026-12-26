using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Contracts.Tables.World
{
    public class NameFilterTable : Table<NameFilterEntry>
    {
        public const string Path = "tables/name-filter.json";

        public NameFilterTable(IEnumerable<NameFilterEntry> entries) : base(entries)
        {
        }

        public bool IsAllowed(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            return this.All(entry => entry.Text.Length == 0
                                     || name.IndexOf(entry.Text, StringComparison.Ordinal) < 0);
        }
    }
}
