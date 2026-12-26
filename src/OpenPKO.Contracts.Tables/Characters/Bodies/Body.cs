using System.Collections.Generic;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters.Bodies
{
    [JsonConverter(typeof(BodyConverter))]
    public abstract class Body
    {
        [JsonProperty("kind", Order = int.MinValue)] public CharacterKind Kind;
        [JsonProperty("rigId", Order = int.MinValue + 1)] public int RigId;
        [JsonProperty("scale", Order = 1)] public Float3 Scale = new Float3(1f, 1f, 1f);
        [JsonProperty("opacity", Order = 2)] public float Opacity = 1f;
        [JsonProperty("castsShadow", Order = 3)] public bool CastsShadow = true;
    }

    public class PlayerBody : Body
    {
        [JsonProperty("defaultItemIds")] public Dictionary<EquipmentSlot, int> DefaultItemIds =
            new Dictionary<EquipmentSlot, int>();
    }

    public class CreatureBody : Body
    {
        [JsonProperty("modelPath")] public string ModelPath;
    }

    public class ShipBody : Body
    {
        [JsonProperty("partPaths")] public Dictionary<ShipSlot, string> PartPaths =
            new Dictionary<ShipSlot, string>();
    }

    public class TowerBody : Body
    {
        [JsonProperty("partPaths")] public Dictionary<TowerSlot, string> PartPaths =
            new Dictionary<TowerSlot, string>();
    }
}
