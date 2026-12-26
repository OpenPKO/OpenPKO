using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class AreaState
    {
        [JsonProperty("effectId", NullValueHandling = NullValueHandling.Ignore)] public int? EffectId;
        [JsonProperty("isCenterCellOnly")] public bool IsCenterCellOnly;
        [JsonProperty("transferTimeScript", NullValueHandling = NullValueHandling.Ignore)]
        public string TransferTimeScript;
    }
}
