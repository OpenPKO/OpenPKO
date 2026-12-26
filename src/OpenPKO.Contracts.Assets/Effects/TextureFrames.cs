using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class TextureFrames
    {
        [JsonProperty("frameTime", Required = Required.Always)]
        public float FrameTime;

        [JsonProperty("textures", Required = Required.Always)]
        public string[] Textures;
    }
}
