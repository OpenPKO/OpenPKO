using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class ItemForge
    {
        [JsonProperty("maxLevel")] public int MaxLevel;
        [JsonProperty("safeLevel")] public int SafeLevel;
    }
}
