using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class AreaEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("kind")] public AreaKind Kind;

        [JsonProperty("musicPath", NullValueHandling = NullValueHandling.Ignore)]
        public string MusicPath;
    }
}
