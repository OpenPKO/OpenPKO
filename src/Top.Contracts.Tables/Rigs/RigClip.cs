using Newtonsoft.Json;

namespace Top.Contracts.Tables.Rigs
{
    public class RigClip
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("file", NullValueHandling = NullValueHandling.Ignore)] public string File;
        [JsonProperty("animation", NullValueHandling = NullValueHandling.Ignore)] public string Animation;
    }
}
