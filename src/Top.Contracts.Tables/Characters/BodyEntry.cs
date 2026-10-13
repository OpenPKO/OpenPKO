using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    [JsonConverter(typeof(BodyEntryConverter))]
    public abstract class BodyEntry
    {
        [JsonProperty("kind", Order = int.MinValue)] public CharacterKind Kind;
        [JsonProperty("rigId", Order = int.MinValue + 1)] public int RigId;
    }

    public class PlayerBodyEntry : BodyEntry
    {
        [JsonProperty("defaultItems")] public int[] DefaultItems = new int[0];
    }

    public class CreatureBodyEntry : BodyEntry
    {
        [JsonProperty("modelPath")] public string ModelPath;
    }

    public class PartsBodyEntry : BodyEntry
    {
        [JsonProperty("partPaths")] public string[] PartPaths = new string[0];
    }
}
