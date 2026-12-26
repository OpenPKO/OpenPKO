using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemRange
    {
        [JsonProperty("min")] public float Min;
        [JsonProperty("max")] public float Max;
    }
}
