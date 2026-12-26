using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class EffectEntry : TableEntry
    {
        [JsonProperty("particleEffect")] public string ParticleEffect;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("kind")] public EffectKind Kind;
        [JsonProperty("dummies")] public int[] Dummies;
        [JsonProperty("secondDummy")] public int SecondDummy;
        [JsonProperty("follow")] public FollowMode Follow;
        [JsonProperty("heightOffset")] public float HeightOffset;
        [JsonProperty("playTime")] public float PlayTime;
        [JsonProperty("loops")] public bool Loops;
        [JsonProperty("repeatsUntilPlayTime")] public bool RepeatsUntilPlayTime;
        [JsonProperty("showsWhileRunning")] public bool ShowsWhileRunning;
        [JsonProperty("lightId")] public int LightId;
        [JsonProperty("baseSize")] public float BaseSize;
    }
}
