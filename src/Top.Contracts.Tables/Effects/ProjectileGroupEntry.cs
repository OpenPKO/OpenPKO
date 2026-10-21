using Newtonsoft.Json;

namespace Top.Contracts.Tables.Effects
{
    public class ProjectileGroupEntry : TableEntry
    {
        [JsonProperty("members")] public ProjectileGroupMember[] Members;
        [JsonProperty("emission")] public ProjectileEmission Emission;
    }
}
