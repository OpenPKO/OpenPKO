using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemEffect
    {
        [JsonProperty("trigger")] public ItemEffectTrigger Trigger;
        [JsonProperty("effectId")] public int EffectId;
        [JsonProperty("dummy", NullValueHandling = NullValueHandling.Ignore)] public int? Dummy;
        [JsonProperty("characterIds", NullValueHandling = NullValueHandling.Ignore)] public int[] CharacterIds;
        [JsonProperty("scale", NullValueHandling = NullValueHandling.Ignore)] public Float3? Scale;
        [JsonProperty("staysInPlace", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool StaysInPlace;
    }
}
