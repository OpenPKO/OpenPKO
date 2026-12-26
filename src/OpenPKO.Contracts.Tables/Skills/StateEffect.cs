using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class StateEffect
    {
        [JsonProperty("effectId")] public int EffectId;
        [JsonProperty("dummy", NullValueHandling = NullValueHandling.Ignore)] public int? Dummy;
    }
}
