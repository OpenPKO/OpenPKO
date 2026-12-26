using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.LegacyBridge.Craft
{
    public static class CraftSkillMapper
    {
        private static readonly IReadOnlyDictionary<CraftSkill, int> TypesBySkill =
            new Dictionary<CraftSkill, int>
            {
                [CraftSkill.Manufacturing] = 0,
                [CraftSkill.Analyze] = 1,
                [CraftSkill.Crafting] = 2,
                [CraftSkill.Cooking] = 3,
            };

        private static readonly IReadOnlyDictionary<int, CraftSkill> SkillsByType =
            TypesBySkill.ToDictionary(pair => pair.Value, pair => pair.Key);

        public static int ToType(CraftSkill skill)
        {
            return TypesBySkill[skill];
        }

        public static CraftSkill? ToSkill(int type)
        {
            return SkillsByType.TryGetValue(type, out var skill) ? skill : null;
        }
    }
}
