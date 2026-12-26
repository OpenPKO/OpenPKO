using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillStateTable : Table<SkillStateEntry>
    {
        public const string Path = "tables/skill-states.json";

        public SkillStateTable(IEnumerable<SkillStateEntry> entries) : base(entries)
        {
        }
    }
}
