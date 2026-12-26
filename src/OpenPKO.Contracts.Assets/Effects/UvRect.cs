using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public struct UvRect
    {
        [JsonProperty("position", Required = Required.Always)]
        public Float2 Position;

        [JsonProperty("size", Required = Required.Always)]
        public Float2 Size;

        public UvRect(Float2 position, Float2 size)
        {
            Position = position;
            Size = size;
        }
    }
}
