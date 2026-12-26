using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemPrefixEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
    }
}
