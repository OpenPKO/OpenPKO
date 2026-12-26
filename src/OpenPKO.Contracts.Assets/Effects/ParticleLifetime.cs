using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleLifetime
    {
        [JsonProperty("life", Required = Required.Always)]
        public float Life;

        [JsonProperty("rangeDivisor", Required = Required.Always)]
        public int RangeDivisor;

        [JsonProperty("loops", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool Loops;
    }
}
