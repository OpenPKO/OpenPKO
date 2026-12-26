using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class CharacterSize
    {
        [JsonProperty("height")] public float Height;
        [JsonProperty("radius")] public float Radius;
    }
}
