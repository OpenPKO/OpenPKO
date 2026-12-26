using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class UvFrames
    {
        [JsonProperty("frameTime", Required = Required.Always)]
        public float FrameTime;

        [JsonProperty("rects", Required = Required.Always)]
        public UvRect[] Rects;
    }
}
