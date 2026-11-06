using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class FairySkillEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("typeId")] public int TypeId;
        [JsonProperty("level")] public int Level;
    }
}
