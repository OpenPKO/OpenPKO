using Newtonsoft.Json;

namespace Top.Contracts.Tables.Ships
{
    public class ShipEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("hullPartId")] public int HullPartId;
    }
}
