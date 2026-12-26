using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace OpenPKO.Contracts.Assets.Effects
{
    internal static class EffectJson
    {
        private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            Converters =
            {
                new StringEnumConverter(new CamelCaseNamingStrategy()) { AllowIntegerValues = false }
            },
        });

        public static T Read<T>(Stream stream, string kind) where T : class
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024, leaveOpen: true);
            using var json = new JsonTextReader(reader);

            return Serializer.Deserialize<T>(json)
                   ?? throw new JsonSerializationException($"the file holds no {kind}");
        }

        public static void Write(Stream stream, object value)
        {
            using var writer = new StreamWriter(stream, new UTF8Encoding(false), bufferSize: 1024, leaveOpen: true);

            Serializer.Serialize(writer, value);
        }
    }
}
