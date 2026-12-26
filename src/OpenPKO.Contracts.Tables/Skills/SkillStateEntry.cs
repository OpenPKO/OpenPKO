using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillStateEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)] public string Description;
        [JsonProperty("isCancelable")] public bool IsCancelable;
        [JsonProperty("isHarmful")] public bool IsHarmful;
        [JsonProperty("replaceRule")] public StateReplaceRule ReplaceRule;
        [JsonProperty("addScript", NullValueHandling = NullValueHandling.Ignore)] public string AddScript;
        [JsonProperty("repeatInterval", NullValueHandling = NullValueHandling.Ignore)] public float? RepeatInterval;
        [JsonProperty("removeScript", NullValueHandling = NullValueHandling.Ignore)] public string RemoveScript;
        [JsonProperty("restrictions")] public StateRestriction[] Restrictions = new StateRestriction[0];
        [JsonProperty("makesInvincible")] public bool MakesInvincible;
        [JsonProperty("visibility", NullValueHandling = NullValueHandling.Ignore)] public StateVisibility? Visibility;
        [JsonProperty("effect", NullValueHandling = NullValueHandling.Ignore)] public StateEffect Effect;
        [JsonProperty("hitEffect", NullValueHandling = NullValueHandling.Ignore)] public StateEffect HitEffect;
        [JsonProperty("actionIds")] public int[] ActionIds = new int[0];
        [JsonProperty("makesDizzy")] public bool MakesDizzy;
        [JsonProperty("levelIconPaths")] public string[] LevelIconPaths = new string[0];
        [JsonProperty("chargedEquipSlot", NullValueHandling = NullValueHandling.Ignore)] public int? ChargedEquipSlot;
        [JsonProperty("areaState", NullValueHandling = NullValueHandling.Ignore)] public AreaState AreaState;
    }
}
