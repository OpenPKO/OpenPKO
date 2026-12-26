using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OpenPKO.Contracts.Tables.Characters.Bodies
{
    public class BodyConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(Body);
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

        private static Body CreateEntry(JObject json, JsonSerializer serializer)
        {
            return json["kind"]?.ToObject<CharacterKind>(serializer) switch
            {
                CharacterKind.Player => new PlayerBody(),
                CharacterKind.Creature => new CreatureBody(),
                CharacterKind.Ship => new ShipBody(),
                CharacterKind.Tower => new TowerBody(),
                var kind => throw new JsonSerializationException($"a body has no load path for kind '{kind}'"),
            };
        }
    }
}
