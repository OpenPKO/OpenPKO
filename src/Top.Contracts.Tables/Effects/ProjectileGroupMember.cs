using Newtonsoft.Json;

namespace Top.Contracts.Tables.Effects
{
    public class ProjectileGroupMember
    {
        [JsonProperty("projectileId")] public int ProjectileId;
        [JsonProperty("count")] public int Count;
    }
}
