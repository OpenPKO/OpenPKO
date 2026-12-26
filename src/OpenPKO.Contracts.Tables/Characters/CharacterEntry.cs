using Newtonsoft.Json;
using OpenPKO.Contracts.Tables.Characters.Bodies;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class CharacterEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("controlType")] public ControlType ControlType;
        [JsonProperty("body")] public Body Body;
        [JsonProperty("size")] public CharacterSize Size = new CharacterSize();
        [JsonProperty("movement")] public CharacterMovement Movement = new CharacterMovement();
        [JsonProperty("portrait")] public PortraitCamera Portrait;
        [JsonProperty("sounds")] public CharacterSounds Sounds = new CharacterSounds();
        [JsonProperty("effects")] public CharacterEffects Effects = new CharacterEffects();
        [JsonProperty("transitions")] public CharacterTransitions Transitions = new CharacterTransitions();
        [JsonProperty("restActionId")] public int RestActionId;
        [JsonProperty("deathKnockbackChance")] public float DeathKnockbackChance;
        [JsonProperty("level")] public int Level;
        [JsonProperty("experience")] public int Experience;
        [JsonProperty("stats")] public CharacterStats Stats = new CharacterStats();
        [JsonProperty("offHandEfficiency")] public float OffHandEfficiency;
        [JsonProperty("cannonballSpeed")] public int CannonballSpeed;
        [JsonProperty("ai")] public CharacterAi Ai = new CharacterAi();
        [JsonProperty("skills")] public AiSkill[] Skills = new AiSkill[0];
        [JsonProperty("loot")] public LootItem[] Loot = new LootItem[0];
        [JsonProperty("questLoot")] public LootItem[] QuestLoot = new LootItem[0];
        [JsonProperty("startingStats")] public StartingStats StartingStats;
    }
}
