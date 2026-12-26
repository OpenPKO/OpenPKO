using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleKeyframe
    {
        [JsonProperty("size", Required = Required.Always)]
        public float Size;

        [JsonProperty("color", Required = Required.Always)]
        public Rgba Color;

        [JsonProperty("angle", Required = Required.Always)]
        public Float3 Angle;
    }
}
