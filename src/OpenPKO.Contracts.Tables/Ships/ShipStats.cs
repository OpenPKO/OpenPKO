using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Ships
{
    public class ShipStats
    {
        [JsonProperty("attack")] public int Attack;
        [JsonProperty("firingSpeed")] public int FiringSpeed;
        [JsonProperty("durability")] public int Durability;
        [JsonProperty("defense")] public int Defense;
        [JsonProperty("fuel")] public int Fuel;
        [JsonProperty("fuelUsage")] public int FuelUsage;
        [JsonProperty("speed")] public int Speed;
        [JsonProperty("capacity")] public int Capacity;
    }
}
