using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class RotationLoop
    {
        [JsonProperty("axis", Required = Required.Always)]
        public Float3 Axis;

        [JsonProperty("speed", Required = Required.Always)]
        public float Speed;
    }
}
