using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class ItemRange
    {
        [JsonProperty("value")] public int Value;
        [JsonProperty("maxValue")] public int MaxValue;
    }
}
