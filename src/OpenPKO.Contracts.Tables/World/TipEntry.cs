using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class TipEntry : TableEntry
    {
        [JsonProperty("text")] public string Text;
    }
}
