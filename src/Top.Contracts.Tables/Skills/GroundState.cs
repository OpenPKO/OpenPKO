using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class GroundState
    {
        [JsonProperty("effectId", NullValueHandling = NullValueHandling.Ignore)] public int? EffectId;
        [JsonProperty("isCenterCellOnly")] public bool IsCenterCellOnly;
        [JsonProperty("transferTimeScript", NullValueHandling = NullValueHandling.Ignore)]
        public string TransferTimeScript;
    }
}
