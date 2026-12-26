using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class LowHpEffect
    {
        [JsonProperty("below")] public float Below;
        [JsonProperty("effectId")] public int EffectId;
    }
}
