using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class SpawnAreaEntry : TableEntry
    {
        [JsonProperty("start")] public Float2 Start;
        [JsonProperty("end")] public Float2 End;
        [JsonProperty("monsterIds")] public int[] MonsterIds;
        [JsonProperty("mapName")] public string MapName;
    }
}
