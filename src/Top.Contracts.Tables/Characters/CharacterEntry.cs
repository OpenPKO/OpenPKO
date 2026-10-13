using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    public class CharacterEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("body")] public BodyEntry Body;
        [JsonProperty("height")] public float Height;
        [JsonProperty("radius")] public int Radius;
        [JsonProperty("territory")] public int Territory;
        [JsonProperty("seaHeight")] public int SeaHeight;
        [JsonProperty("effectAction", NullValueHandling = NullValueHandling.Ignore)] public EffectAction EffectAction;
    }
}
