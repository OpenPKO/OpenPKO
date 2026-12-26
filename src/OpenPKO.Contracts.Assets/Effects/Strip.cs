using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class Strip
    {
        [JsonProperty("startDummy", Required = Required.Always)]
        public uint StartDummy;

        [JsonProperty("endDummy", Required = Required.Always)]
        public uint EndDummy;

        [JsonProperty("maxSamples", Required = Required.Always)]
        public int MaxSamples;

        [JsonProperty("interval", Required = Required.Always)]
        public float Interval;

        [JsonProperty("life", Required = Required.Always)]
        public float Life;

        [JsonProperty("color", Required = Required.Always)]
        public Rgba Color;

        [JsonProperty("texture", Required = Required.Always)]
        public string Texture;

        [JsonProperty("blend", Required = Required.Always)]
        public BlendClass Blend;
    }
}
