using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class CharacterEffects
    {
        [JsonProperty("attachedEffectIds")] public int[] AttachedEffectIds = new int[0];
        [JsonProperty("animationEventEffects")] public AnimationEventEffect[] AnimationEventEffects =
            new AnimationEventEffect[0];
        [JsonProperty("lowHp")] public LowHpEffect[] LowHp = new LowHpEffect[0];
        [JsonProperty("spawnEffectId")] public int SpawnEffectId;
        [JsonProperty("deathEffectId")] public int DeathEffectId;
    }
}
