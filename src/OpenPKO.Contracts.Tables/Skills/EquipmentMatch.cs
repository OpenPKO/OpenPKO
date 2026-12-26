using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class EquipmentMatch
    {
        [JsonProperty("slot")] public int Slot;
        [JsonProperty("typeId", NullValueHandling = NullValueHandling.Ignore)] public int? TypeId;
        [JsonProperty("itemId", NullValueHandling = NullValueHandling.Ignore)] public int? ItemId;
    }
}
