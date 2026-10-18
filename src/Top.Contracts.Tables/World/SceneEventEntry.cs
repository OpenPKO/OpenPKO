using Newtonsoft.Json;

namespace Top.Contracts.Tables.World
{
    public class SceneEventEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("kind")] public SceneEventKind Kind;
        [JsonProperty("trigger")] public SceneEventTrigger Trigger;
        [JsonProperty("triggerRadius")] public float TriggerRadius;
        [JsonProperty("effectId", NullValueHandling = NullValueHandling.Ignore)] public int? EffectId;
        [JsonProperty("soundId", NullValueHandling = NullValueHandling.Ignore)] public int? SoundId;
        [JsonProperty("bornEffectId", NullValueHandling = NullValueHandling.Ignore)] public int? BornEffectId;
        [JsonProperty("cursor")] public SceneEventCursor Cursor;
        [JsonProperty("usableBy")] public SceneEventUser UsableBy;

        public bool IsUsableBy(bool isOnBoat)
        {
            return UsableBy == SceneEventUser.Any || (UsableBy == SceneEventUser.Boat) == isOnBoat;
        }
    }
}
