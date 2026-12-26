using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillArea
    {
        [JsonProperty("kind")] public SkillAreaKind Kind;
        [JsonProperty("shape", NullValueHandling = NullValueHandling.Ignore)] public SkillAreaShape? Shape;
        [JsonProperty("radius")] public float Radius;
        [JsonProperty("angle")] public int Angle;
        [JsonProperty("script", NullValueHandling = NullValueHandling.Ignore)] public string Script;
        [JsonProperty("stateScript", NullValueHandling = NullValueHandling.Ignore)]
        public string StateScript;
    }
}
