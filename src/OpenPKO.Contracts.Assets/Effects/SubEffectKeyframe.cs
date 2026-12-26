using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class SubEffectKeyframe
    {
        [JsonProperty("time", Required = Required.Always)]
        public float Time;

        [JsonProperty("scale", Required = Required.Always)]
        public Float3 Scale;

        [JsonProperty("angle", Required = Required.Always)]
        public Float3 Angle;

        [JsonProperty("position", Required = Required.Always)]
        public Float3 Position;

        [JsonProperty("color", Required = Required.Always)]
        public Rgba Color;

        [JsonProperty("shape", NullValueHandling = NullValueHandling.Ignore)]
        public ShapeKeyframe Shape;
    }
}
