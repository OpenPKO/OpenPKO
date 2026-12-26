using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class MapEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("mapPath")] public string MapPath;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("showsAreaNames")] public bool ShowsAreaNames;
        [JsonProperty("startPosition")] public Float2 StartPosition;
        [JsonProperty("lightDirection")] public Float3 LightDirection;
        [JsonProperty("lightColor")] public Rgb LightColor;
    }
}
