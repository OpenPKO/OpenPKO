using Newtonsoft.Json;

namespace Top.Contracts.Tables.Ships
{
    public class ShipPartEntry : TableEntry
    {
        [JsonProperty("modelPath")] public string ModelPath;
        [JsonProperty("propellerPartIds")] public int[] PropellerPartIds = new int[0];
    }
}
