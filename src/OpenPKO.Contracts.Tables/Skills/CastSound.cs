using Newtonsoft.Json;

namespace Top.Contracts.Tables.Skills
{
    public class CastSound
    {
        [JsonProperty("at")] public CastEvent At;
        [JsonProperty("path")] public string Path;
    }
}
