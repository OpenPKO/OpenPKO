using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class StartingStats
    {
        [JsonProperty("experience")] public int Experience;
        [JsonProperty("nextLevelExperience")] public int NextLevelExperience;
        [JsonProperty("reputation")] public int Reputation;
        [JsonProperty("attributePoints")] public int AttributePoints;
        [JsonProperty("skillPoints")] public int SkillPoints;
        [JsonProperty("gold")] public int Gold;
    }
}
