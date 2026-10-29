using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class CastEffect
    {
        [JsonProperty("at")] public CastEvent At;
        [JsonProperty("effectId")] public int EffectId;
        [JsonProperty("dummy", NullValueHandling = NullValueHandling.Ignore)] public int? Dummy;
        [JsonProperty("itemDummy", NullValueHandling = NullValueHandling.Ignore)] public int? ItemDummy;
        [JsonProperty("scaleToArea", NullValueHandling = NullValueHandling.Ignore)] public bool? ScaleToArea;
    }
}
