using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class CastSound
    {
        [JsonProperty("at")] public CastEvent At;
        [JsonProperty("path")] public string Path;
    }
}
