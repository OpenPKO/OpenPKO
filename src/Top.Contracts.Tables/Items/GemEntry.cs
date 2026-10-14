using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class GemEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("itemId")] public int ItemId;
        [JsonProperty("color")] public Rgb Color;
        [JsonProperty("bonus")] public GemBonus Bonus;
        [JsonProperty("allowedItemTypeIds")] public int[] AllowedItemTypeIds = new int[0];
        [JsonProperty("maxLevel")] public int MaxLevel;
    }
}
