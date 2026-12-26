using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class ProjectileEntry : TableEntry
    {
        [JsonProperty("modelEffects")] public string[] ModelEffects;
        [JsonProperty("speed")] public float Speed;
        [JsonProperty("particleEffects")] public string[] ParticleEffects;
        [JsonProperty("motion")] public ProjectileMotion Motion;
        [JsonProperty("lightId")] public int LightId;
        [JsonProperty("resultParticleEffect")] public string ResultParticleEffect;
    }
}
