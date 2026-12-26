using System.Collections.Generic;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class GemEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("itemId")] public int ItemId;
        [JsonProperty("color")] public Rgb Color;
        [JsonProperty("glowClass")] public int GlowClass;
        [JsonProperty("itemTypeIds")] public int[] ItemTypeIds = new int[0];
        [JsonProperty("bonus")] public Dictionary<CharacterStat, ItemStatBonus> Bonus =
            new Dictionary<CharacterStat, ItemStatBonus>();
    }
}
