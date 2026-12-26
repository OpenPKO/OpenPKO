using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class CharacterMovement
    {
        [JsonProperty("terrain")] public MovementTerrain Terrain;
        [JsonProperty("seaLevelOffset")] public float SeaLevelOffset;
        [JsonProperty("rotatable")] public bool Rotatable = true;
        [JsonProperty("liftable")] public bool Liftable = true;
    }
}
