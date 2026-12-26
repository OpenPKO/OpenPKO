using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class MonsterListEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("level")] public int Level;
        [JsonProperty("position")] public Float2 Position;
        [JsonProperty("mapName")] public string MapName;
    }
}
