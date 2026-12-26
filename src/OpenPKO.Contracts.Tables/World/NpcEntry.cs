using Newtonsoft.Json;
using OpenPKO.Contracts;

namespace OpenPKO.Contracts.Tables.World
{
    public class NpcEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("position")] public Float2 Position;
        [JsonProperty("mapName")] public string MapName;
    }
}
