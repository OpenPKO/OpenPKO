using Newtonsoft.Json;

namespace Top.Contracts.Tables.World
{
    public class NpcEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("mapName")] public string MapName;
    }
}
