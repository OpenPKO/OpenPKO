using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Rigs
{
    public class RigClip
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("filePath", NullValueHandling = NullValueHandling.Ignore)] public string FilePath;
        [JsonProperty("animation", NullValueHandling = NullValueHandling.Ignore)] public string Animation;

        [JsonProperty("turnTime", NullValueHandling = NullValueHandling.Ignore)] public float? TurnTime;

        public double ToSourceTime(double time, double length)
        {
            if (TurnTime is not { } turn || turn <= 0f || turn >= length)
            {
                return time;
            }

            var half = length / 2.0;

            return time <= half ? time * turn / half : turn + ((time - half) * (length - turn) / half);
        }
    }
}
