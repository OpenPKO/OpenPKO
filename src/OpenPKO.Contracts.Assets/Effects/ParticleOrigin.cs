using Newtonsoft.Json;

namespace Top.Contracts.Assets.Effects
{
    public class ParticleOrigin
    {
        [JsonProperty("kind", Required = Required.Always)]
        public OriginKind Kind;

        [JsonProperty("size", NullValueHandling = NullValueHandling.Ignore)]
        public Float3? Size;

        [JsonProperty("radius", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float Radius;
    }
}
