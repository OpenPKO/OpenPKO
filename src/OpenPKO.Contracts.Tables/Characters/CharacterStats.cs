using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class CharacterStats
    {
        [JsonProperty("hp")] public int Hp;
        [JsonProperty("sp")] public int Sp;
        [JsonProperty("minAttack")] public int MinAttack;
        [JsonProperty("maxAttack")] public int MaxAttack;
        [JsonProperty("defense")] public int Defense;
        [JsonProperty("physicalResist")] public int PhysicalResist;
        [JsonProperty("hitRate")] public int HitRate;
        [JsonProperty("dodgeRate")] public int DodgeRate;
        [JsonProperty("criticalChance")] public float CriticalChance;
        [JsonProperty("dropChanceBonus")] public float DropChanceBonus;
        [JsonProperty("hpRecovery")] public int HpRecovery;
        [JsonProperty("spRecovery")] public int SpRecovery;
        [JsonProperty("attackSpeed")] public float AttackSpeed;
        [JsonProperty("attackRange")] public float AttackRange;
        [JsonProperty("moveSpeed")] public float MoveSpeed;
        [JsonProperty("gatheringSpeed")] public int GatheringSpeed;
        [JsonProperty("strength")] public int Strength;
        [JsonProperty("agility")] public int Agility;
        [JsonProperty("accuracy")] public int Accuracy;
        [JsonProperty("constitution")] public int Constitution;
        [JsonProperty("spirit")] public int Spirit;
        [JsonProperty("luck")] public int Luck;
    }
}
