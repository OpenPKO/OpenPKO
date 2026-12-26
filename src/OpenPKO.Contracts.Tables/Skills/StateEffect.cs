using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class StateEffect
    {
        [JsonProperty("effectId")] public int EffectId;
        [JsonProperty("dummy", NullValueHandling = NullValueHandling.Ignore)] public int? Dummy;
    }
}
