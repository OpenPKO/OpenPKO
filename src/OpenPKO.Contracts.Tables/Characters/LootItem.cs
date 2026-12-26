using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class LootItem
    {
        [JsonProperty("itemId")] public int ItemId;
        [JsonProperty("chance")] public float Chance;
    }
}
