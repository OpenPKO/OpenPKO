using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class SkillTarget
    {
        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)] public SkillTargetType? Type;
        [JsonProperty("terrain")] public SkillTerrain Terrain;
        [JsonProperty("distance")] public float Distance;
        [JsonProperty("area", NullValueHandling = NullValueHandling.Ignore)] public SkillArea Area;
    }
}
