using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Top.Contracts.Tables.Characters
{
    public class BodyEntryConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(BodyEntry);
        }

        public override bool CanWrite => false;

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                return null;
            }

            var json = JObject.Load(reader);
            var entry = CreateEntry(json, serializer);

            serializer.Populate(json.CreateReader(), entry);

            return entry;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            throw new NotSupportedException();
        }

        private static BodyEntry CreateEntry(JObject json, JsonSerializer serializer)
        {
            return json["kind"]?.ToObject<CharacterKind>(serializer) switch
            {
                CharacterKind.Player => new PlayerBodyEntry(),
                CharacterKind.Creature => new CreatureBodyEntry(),
                CharacterKind.Boat or CharacterKind.Tower => new PartsBodyEntry(),
                var kind => throw new JsonSerializationException($"a body has no load path for kind '{kind}'"),
            };
        }
    }
}
