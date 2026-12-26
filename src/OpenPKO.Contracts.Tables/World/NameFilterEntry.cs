using Newtonsoft.Json;

namespace Top.Contracts.Tables.World
{
    public class NameFilterEntry : TableEntry
    {
        [JsonProperty("text")] public string Text;
    }
}
