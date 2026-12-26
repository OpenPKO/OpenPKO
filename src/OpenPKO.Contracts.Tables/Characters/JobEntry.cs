using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class JobEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
    }
}
