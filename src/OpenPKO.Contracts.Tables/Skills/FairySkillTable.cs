using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class FairySkillTable : Table<FairySkillEntry>
    {
        public const string Path = "tables/fairy-skills.json";

        private readonly Dictionary<(int TypeId, int Level), FairySkillEntry> _byTypeAndLevel;

        public FairySkillTable(IEnumerable<FairySkillEntry> entries) : base(entries)
        {
            _byTypeAndLevel = this
                .GroupBy(entry => (entry.TypeId, entry.Level))
                .ToDictionary(group => group.Key, group => group.First());
        }

        public bool TryGetByTypeAndLevel(int typeId, int level, out FairySkillEntry entry)
        {
            return _byTypeAndLevel.TryGetValue((typeId, level), out entry);
        }
    }
}
