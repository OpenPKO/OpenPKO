using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemTypeEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
    }
}
