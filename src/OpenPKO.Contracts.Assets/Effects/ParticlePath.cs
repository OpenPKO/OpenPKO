using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticlePath
    {
        [JsonProperty("speed", Required = Required.Always)]
        public float Speed;

        [JsonProperty("points", Required = Required.Always)]
        public Float3[] Points;
    }
}
