using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    public class TerrainEntry : TableEntry
    {
        [JsonProperty("texturePath")] public string TexturePath;
        [JsonProperty("editorCategory")] public int EditorCategory;
        [JsonProperty("leavesFootprints")] public bool LeavesFootprints;
    }
}
