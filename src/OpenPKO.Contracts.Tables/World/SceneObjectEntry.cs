using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.World
{
    [JsonConverter(typeof(SceneObjectEntryConverter))]
    public class SceneObjectEntry : TableEntry
    {
        [JsonProperty("modelPath")] public string ModelPath;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("kind")] public SceneObjectKind Kind;
        [JsonProperty("enableDirectionalLight")] public bool EnableDirectionalLight;
        [JsonProperty("enablePointLights")] public bool EnablePointLights;
        [JsonProperty("editorCategory")] public int EditorCategory;
        [JsonProperty("flag")] public int Flag;
        [JsonProperty("usesAreaAmbientColor")] public bool UsesAreaAmbientColor;
        [JsonProperty("usesTerrainColor")] public bool UsesTerrainColor;
    }


    public class PointLightEntry : SceneObjectEntry
    {
        [JsonProperty("color")] public Rgb Color;
        [JsonProperty("range")] public int Range;
        [JsonProperty("attenuation")] public float Attenuation;
        [JsonProperty("animationId")] public int AnimationId;
        [JsonProperty("animation", NullValueHandling = NullValueHandling.Ignore)] public PointLightKey[] Animation;
    }

    public class PointLightKey
    {
        [JsonProperty("frame")] public int Frame;
        [JsonProperty("color")] public Rgb Color;
        [JsonProperty("range")] public float Range;
    }

    public class AmbientLightEntry : SceneObjectEntry
    {
        [JsonProperty("color")] public Rgb Color;
    }

    public class FogEntry : SceneObjectEntry
    {
        [JsonProperty("color")] public Rgb Color;
    }

    public class SoundEntry : SceneObjectEntry
    {
        [JsonProperty("soundPath")] public string SoundPath;
        [JsonProperty("maxDistance")] public float MaxDistance;
    }

    public class PostureEntry : SceneObjectEntry
    {
        [JsonProperty("posture")] public PostureKind Posture;
        [JsonProperty("anchor")] public Float3 Anchor;
        [JsonProperty("yaw")] public float Yaw;
    }

    public class FadeEntry : SceneObjectEntry
    {
        [JsonProperty("fade")] public SceneObjectFade Fade;
    }

    public class SceneObjectFade
    {
        [JsonProperty("meshIndices")] public int[] MeshIndices;
        [JsonProperty("minOpacity")] public float MinOpacity;
    }
}
