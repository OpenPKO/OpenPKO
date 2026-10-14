using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class ItemStatBonus
    {
        [JsonProperty("percent")] public float Percent;
        [JsonProperty("min")] public float Min;
        [JsonProperty("max")] public float Max;
    }
}
