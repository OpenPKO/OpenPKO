using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleEnd
    {
        [JsonProperty("kind", Required = Required.Always)]
        public EndKind Kind;

        [JsonProperty("distance", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float Distance;
    }
}
