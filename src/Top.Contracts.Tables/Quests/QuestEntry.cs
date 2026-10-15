using Newtonsoft.Json;

namespace Top.Contracts.Tables.Quests
{
    public class QuestEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("kind")] public QuestKind Kind;
    }
}
