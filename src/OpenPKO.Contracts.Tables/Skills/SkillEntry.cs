using System.Collections.Generic;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("iconPath", NullValueHandling = NullValueHandling.Ignore)] public string IconPath;
        [JsonProperty("hint")] public SkillHint Hint = new SkillHint();
        [JsonProperty("category")] public SkillCategory Category;
        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)] public SkillType? Type;
        [JsonProperty("isHelpful")] public bool IsHelpful;
        [JsonProperty("requiredJobIds")] public int[] RequiredJobIds = new int[0];
        [JsonProperty("requiredSkills")] public Dictionary<int, int> RequiredSkills = new Dictionary<int, int>();
        [JsonProperty("requiredEquipment")] public EquipmentMatch[][] RequiredEquipment = new EquipmentMatch[0][];
        [JsonProperty("requiredShipPartIds")] public int[] RequiredShipPartIds = new int[0];
        [JsonProperty("isShipSkill")] public bool IsShipSkill;
        [JsonProperty("maxLevel")] public int MaxLevel;
        [JsonProperty("skillPointCost")] public int SkillPointCost;
        [JsonProperty("isPlayerUpgradable")] public bool IsPlayerUpgradable;
        [JsonProperty("showsAsUsable")] public bool ShowsAsUsable;
        [JsonProperty("enableScript", NullValueHandling = NullValueHandling.Ignore)] public string EnableScript;
        [JsonProperty("disableScript", NullValueHandling = NullValueHandling.Ignore)] public string DisableScript;
        [JsonProperty("target")] public SkillTarget Target = new SkillTarget();
        [JsonProperty("cast")] public SkillCast Cast = new SkillCast();
        [JsonProperty("impact")] public SkillImpact Impact = new SkillImpact();
    }
}
