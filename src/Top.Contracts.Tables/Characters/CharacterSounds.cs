using Newtonsoft.Json;

namespace Top.Contracts.Tables.Characters
{
    public class CharacterSounds
    {
        [JsonProperty("footstepPath")] public string FootstepPath;
        [JsonProperty("breathPath")] public string BreathPath;
        [JsonProperty("deathPath")] public string DeathPath;
    }
}
