using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class SkillHint
    {
        [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)] public string Description;
        [JsonProperty("effect", NullValueHandling = NullValueHandling.Ignore)] public string Effect;
        [JsonProperty("cost", NullValueHandling = NullValueHandling.Ignore)] public string Cost;
    }
}
