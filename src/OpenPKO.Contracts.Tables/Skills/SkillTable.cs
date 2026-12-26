using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillTable : Table<SkillEntry>
    {
        public const string Path = "tables/skills.json";

        public SkillTable(IEnumerable<SkillEntry> entries) : base(entries)
        {
        }
    }
}
