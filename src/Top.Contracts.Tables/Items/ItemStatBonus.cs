using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class ItemStatBonus
    {
        [JsonProperty("percent")] public float Percent;
        [JsonProperty("min")] public int Min;
        [JsonProperty("max")] public int Max;
    }
}
