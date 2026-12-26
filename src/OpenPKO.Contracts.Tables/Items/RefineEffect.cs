using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class RefineEffect
    {
        [JsonProperty("refineType")] public int RefineType;
        [JsonProperty("characterId")] public int CharacterId;
        [JsonProperty("level")] public int Level;
        [JsonProperty("effectId")] public int EffectId;
        [JsonProperty("dummy")] public int Dummy;
        [JsonProperty("scale")] public float Scale;
    }
}
