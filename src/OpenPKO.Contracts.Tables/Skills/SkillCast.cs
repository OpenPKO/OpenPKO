using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class SkillCast
    {
        [JsonProperty("spCost")] public LevelValue SpCost;
        [JsonProperty("energyCost")] public LevelValue EnergyCost;
        [JsonProperty("cooldown", NullValueHandling = NullValueHandling.Ignore)] public LevelValue Cooldown;
        [JsonProperty("repeats")] public bool Repeats;
        [JsonProperty("operations")] public int[] Operations = new int[0];
        [JsonProperty("toggleStateId")] public int ToggleStateId;
        [JsonProperty("script", NullValueHandling = NullValueHandling.Ignore)] public string Script;
        [JsonProperty("actionIds")] public int[] ActionIds = new int[0];
        [JsonProperty("picksRandomAction")] public bool PicksRandomAction;
        [JsonProperty("sounds")] public CastSound[] Sounds = new CastSound[0];
        [JsonProperty("effects")] public CastEffect[] Effects = new CastEffect[0];
        [JsonProperty("projectile", NullValueHandling = NullValueHandling.Ignore)] public CastProjectile Projectile;
    }
}
