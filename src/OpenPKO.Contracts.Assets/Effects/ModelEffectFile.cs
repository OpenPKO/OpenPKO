using System.IO;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ModelEffectFile
    {
        public const string Folder = "effects/models";

        public const string Extension = ".json";

        [JsonProperty("rotation", NullValueHandling = NullValueHandling.Ignore)]
        public RotationLoop Rotation;

        [JsonProperty("subEffects", Required = Required.Always)]
        public SubEffect[] SubEffects;

        public static string ContentPath(string name) => $"{Folder}/{name.ToLowerInvariant()}{Extension}";

        public static string NameOf(string contentPath) => Path.GetFileNameWithoutExtension(contentPath);

        public static ModelEffectFile Read(Stream stream) => EffectJson.Read<ModelEffectFile>(stream, "model effect");

        public void Write(Stream stream) => EffectJson.Write(stream, this);
    }
}
