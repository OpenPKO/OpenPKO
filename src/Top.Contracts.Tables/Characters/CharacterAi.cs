using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    public class CharacterAi
    {
        [JsonProperty("type")] public AiType Type;
        [JsonProperty("visionRange")] public float VisionRange;
        [JsonProperty("chaseRange")] public float ChaseRange;
    }
}
