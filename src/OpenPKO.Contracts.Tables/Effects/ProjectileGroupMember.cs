using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class ProjectileGroupMember
    {
        [JsonProperty("projectileId")] public int ProjectileId;
        [JsonProperty("count")] public int Count;
    }
}
