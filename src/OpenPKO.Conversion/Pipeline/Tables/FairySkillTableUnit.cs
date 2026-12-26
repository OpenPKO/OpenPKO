using System.Collections.Generic;
using System.Linq;
using Top.Contracts.Tables;
using Top.Contracts.Tables.Skills;

namespace Top.Conversion.Pipeline.Tables
{
    public class FairySkillTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "fairy-skills";

        public string Path => FairySkillTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.FairySkills?.Select(row => new FairySkillEntry
            {
                Id = row.Id,
                Name = row.Name,
                TypeId = row.AbilityType,
                Level = row.AbilityIndex,
            });
        }
    }
}
