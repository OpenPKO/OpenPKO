using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    [JsonConverter(typeof(LevelValueConverter))]
    public class LevelValue
    {
        public float Number;
        public string Script;
    }
}
