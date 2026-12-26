using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class PortraitCamera
    {
        [JsonProperty("angle")] public int Angle;
        [JsonProperty("distance")] public float Distance;
        [JsonProperty("height")] public float Height;
    }
}
