using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleVelocity
    {
        [JsonProperty("kind", Required = Required.Always)]
        public VelocityKind Kind;

        [JsonProperty("speed", Required = Required.Always)]
        public float Speed;

        [JsonProperty("direction", NullValueHandling = NullValueHandling.Ignore)]
        public Float3? Direction;

        [JsonProperty("randomSigns", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool RandomSigns;

        [JsonProperty("rangeDivisor", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public int RangeDivisor;
    }
}
