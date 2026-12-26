using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class NameFilterEntry : TableEntry
    {
        [JsonProperty("text")] public string Text;
    }
}
