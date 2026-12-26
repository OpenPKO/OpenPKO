using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Ships
{
    public class ShipEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("characterId")] public int CharacterId;
        [JsonProperty("hullPartId")] public int HullPartId;
        [JsonProperty("bowPartIds")] public int[] BowPartIds = new int[0];
        [JsonProperty("enginePartIds")] public int[] EnginePartIds = new int[0];
        [JsonProperty("cannonPartIds")] public int[] CannonPartIds = new int[0];
        [JsonProperty("componentPartIds")] public int[] ComponentPartIds = new int[0];
        [JsonProperty("maximumStats")] public ShipStats MaximumStats = new ShipStats();
    }
}
