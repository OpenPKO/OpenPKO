using Newtonsoft.Json;

namespace Top.Contracts.Tables.Ships
{
    public class ShipEntry : TableEntry
    {
        [JsonProperty("hullPartId")] public int HullPartId;
    }
}
