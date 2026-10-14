using Newtonsoft.Json;

namespace Top.Contracts.Tables.Rigs
{
    public class RigClip
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("filePath", NullValueHandling = NullValueHandling.Ignore)] public string FilePath;
        [JsonProperty("animation", NullValueHandling = NullValueHandling.Ignore)] public string Animation;
    }
}
