using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemForge
    {
        [JsonProperty("maxLevel")] public int MaxLevel;
        [JsonProperty("safeLevel")] public int SafeLevel;
    }
}
