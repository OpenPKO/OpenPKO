using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class ItemRange
    {
        [JsonProperty("min")] public float Min;
        [JsonProperty("max")] public float Max;
    }
}
