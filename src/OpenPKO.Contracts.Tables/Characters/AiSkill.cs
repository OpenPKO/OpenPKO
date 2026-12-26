using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    public class AiSkill
    {
        [JsonProperty("skillId")] public int SkillId;
        [JsonProperty("chance")] public float Chance;
    }
}
