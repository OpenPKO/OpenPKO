using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class ProjectileGroupEntry : TableEntry
    {
        [JsonProperty("members")] public ProjectileGroupMember[] Members;
        [JsonProperty("emission")] public ProjectileEmission Emission;
    }
}
