using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Characters
{
    public class CharacterTransitions
    {
        [JsonProperty("spawn")] public Transition[] Spawn = new Transition[0];
        [JsonProperty("death")] public Transition[] Death = new Transition[0];
    }
}
