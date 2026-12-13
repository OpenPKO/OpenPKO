using Newtonsoft.Json;
using Top.Contracts.Tables.Rigs;

namespace Top.Contracts.Tables.Characters
{
    public class CharacterSounds
    {
        [JsonProperty("footstepPath")] public string FootstepPath;
        [JsonProperty("breathPath")] public string BreathPath;
        [JsonProperty("deathPath")] public string DeathPath;

        public string SelectAnimationEventSound(string animationEvent)
        {
            return animationEvent switch
            {
                AnimationEvent.Footstep => FootstepPath,
                AnimationEvent.Breath => BreathPath,
                _ => null,
            };
        }
    }
}
