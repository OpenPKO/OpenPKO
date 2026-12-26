using System.IO;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleEffectFile
    {
        public const string Folder = "effects/particles";

        public const string Extension = ".json";

        [JsonProperty("systems", Required = Required.Always)]
        public ParticleSystem[] Systems;

        [JsonProperty("strips")] public Strip[] Strips = [];

        public static string ContentPath(string name) => $"{Folder}/{name.ToLowerInvariant()}{Extension}";

        public static string NameOf(string contentPath) => Path.GetFileNameWithoutExtension(contentPath);

        public static ParticleEffectFile Read(Stream stream) =>
            EffectJson.Read<ParticleEffectFile>(stream, "particle effect");

        public void Write(Stream stream) => EffectJson.Write(stream, this);
    }
}
