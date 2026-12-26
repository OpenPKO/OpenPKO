using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class CastProjectile
    {
        [JsonProperty("at")] public CastEvent At;
        [JsonProperty("projectileId", NullValueHandling = NullValueHandling.Ignore)] public int? ProjectileId;
        [JsonProperty("projectileGroupId", NullValueHandling = NullValueHandling.Ignore)]
        public int? ProjectileGroupId;
        [JsonProperty("speed")] public float Speed;
        [JsonProperty("dummy", NullValueHandling = NullValueHandling.Ignore)] public int? Dummy;
        [JsonProperty("itemDummy", NullValueHandling = NullValueHandling.Ignore)] public int? ItemDummy;
    }
}
