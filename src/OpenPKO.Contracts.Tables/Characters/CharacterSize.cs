using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    public class CharacterSize
    {
        [JsonProperty("height")] public float Height;
        [JsonProperty("radius")] public float Radius;
    }
}
