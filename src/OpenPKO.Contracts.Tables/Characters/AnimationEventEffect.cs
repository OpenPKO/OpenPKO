using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class AnimationEventEffect
    {
        [JsonProperty("event")] public string Event;
        [JsonProperty("effectId")] public int EffectId;
        [JsonProperty("dummy")] public int Dummy;
    }
}
