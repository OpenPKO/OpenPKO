using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleMotion
    {
        [JsonProperty("kind", Required = Required.Always)]
        public MotionKind Kind;

        [JsonProperty("acceleration", NullValueHandling = NullValueHandling.Ignore)]
        public Float3? Acceleration;

        [JsonProperty("jitter", NullValueHandling = NullValueHandling.Ignore)]
        public Float3? Jitter;

        [JsonProperty("orbitSpeed", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float OrbitSpeed;
    }
}
