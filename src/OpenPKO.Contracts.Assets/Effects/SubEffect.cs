using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class SubEffect
    {
        [JsonProperty("mesh", Required = Required.Always)]
        public string Mesh;

        [JsonProperty("segments", NullValueHandling = NullValueHandling.Ignore)]
        public int? Segments;

        [JsonProperty("texture", NullValueHandling = NullValueHandling.Ignore)]
        public string Texture;

        [JsonProperty("textureFrames", NullValueHandling = NullValueHandling.Ignore)]
        public TextureFrames TextureFrames;

        [JsonProperty("blend", Required = Required.Always)]
        public BlendClass Blend;

        [JsonProperty("alpha", Required = Required.Always)]
        public bool Alpha;

        [JsonProperty("billboard", Required = Required.Always)]
        public bool Billboard;

        [JsonProperty("rotateToBoard", Required = Required.Always)]
        public bool RotateToBoard;

        [JsonProperty("uvSource", Required = Required.Always)]
        public UvSource UvSource;

        [JsonProperty("uvFrames", NullValueHandling = NullValueHandling.Ignore)]
        public UvFrames UvFrames;

        [JsonProperty("rotationLoop", NullValueHandling = NullValueHandling.Ignore)]
        public RotationLoop RotationLoop;

        [JsonProperty("keyframes", Required = Required.Always)]
        public SubEffectKeyframe[] Keyframes;
    }
}
