using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemMount
    {
        [JsonProperty("characterId")] public int CharacterId;
        [JsonProperty("boneId")] public int BoneId;
        [JsonProperty("riderHeights")] public float[] RiderHeights = new float[0];
        [JsonProperty("offset")] public Float2 Offset;
        [JsonProperty("riderActionIds")] public int[] RiderActionIds = new int[0];
    }
}
