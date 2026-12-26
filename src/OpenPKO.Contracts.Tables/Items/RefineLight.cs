using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class RefineLight
    {
        [JsonProperty("refineType")] public int RefineType;
        [JsonProperty("level")] public int Level;
        [JsonProperty("texturePath")] public string TexturePath;
    }
}
