using Newtonsoft.Json;

namespace Top.Contracts.Assets.Effects
{
    public class ShapeKeyframe
    {
        [JsonProperty("topRadius", Required = Required.Always)]
        public float TopRadius;

        [JsonProperty("bottomRadius", Required = Required.Always)]
        public float BottomRadius;

        [JsonProperty("height", Required = Required.Always)]
        public float Height;
    }
}
