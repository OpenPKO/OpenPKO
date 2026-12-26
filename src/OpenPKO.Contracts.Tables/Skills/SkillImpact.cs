using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillImpact
    {
        [JsonProperty("trigger")] public HitTrigger Trigger;
        [JsonProperty("script", NullValueHandling = NullValueHandling.Ignore)] public string Script;
        [JsonProperty("targetDummy", NullValueHandling = NullValueHandling.Ignore)] public int? TargetDummy;
        [JsonProperty("effectId", NullValueHandling = NullValueHandling.Ignore)] public int? EffectId;
        [JsonProperty("soundPath", NullValueHandling = NullValueHandling.Ignore)] public string SoundPath;
        [JsonProperty("groundEffectId", NullValueHandling = NullValueHandling.Ignore)] public int? GroundEffectId;
        [JsonProperty("waterEffectId", NullValueHandling = NullValueHandling.Ignore)] public int? WaterEffectId;
    }
}
