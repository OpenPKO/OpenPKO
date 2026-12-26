using System.Collections.Generic;

namespace Top.Contracts.Tables.Skills
{
    public class SkillTable : Table<SkillEntry>
    {
        public const string Path = "tables/skills.json";

        public SkillTable(IEnumerable<SkillEntry> entries) : base(entries)
        {
        }
    }
}
