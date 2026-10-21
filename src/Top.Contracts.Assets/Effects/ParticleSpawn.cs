using Newtonsoft.Json;

namespace Top.Contracts.Assets.Effects
{
    public class ParticleSpawn
    {
        [JsonProperty("kind", Required = Required.Always)]
        public SpawnKind Kind;

        [JsonProperty("interval", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float Interval;

        [JsonProperty("duration", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float Duration;

        [JsonProperty("spawnAtStart", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool SpawnAtStart;
    }
}
