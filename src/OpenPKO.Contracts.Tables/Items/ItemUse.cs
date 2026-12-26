using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemUse
    {
        [JsonProperty("script", NullValueHandling = NullValueHandling.Ignore)] public string Script;
        [JsonProperty("cooldown", NullValueHandling = NullValueHandling.Ignore)] public float? Cooldown;
        [JsonProperty("skillId", NullValueHandling = NullValueHandling.Ignore)] public int? SkillId;
    }
}
