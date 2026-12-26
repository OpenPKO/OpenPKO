using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class RefineEffectEntry : TableEntry
    {
        [JsonProperty("effects")] public RefineEffect[] Effects = new RefineEffect[0];
        [JsonProperty("lights")] public RefineLight[] Lights = new RefineLight[0];
    }
}
