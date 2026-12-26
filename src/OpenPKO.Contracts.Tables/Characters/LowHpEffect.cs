using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    public class LowHpEffect
    {
        [JsonProperty("below")] public float Below;
        [JsonProperty("effectId")] public int EffectId;
    }
}
