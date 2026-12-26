using System;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Skills
{
    public class LevelValueConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(LevelValue);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
            JsonSerializer serializer)
        {
            return reader.TokenType switch
            {
                JsonToken.Null => null,
                JsonToken.String => new LevelValue { Script = (string)reader.Value },
                JsonToken.Integer or JsonToken.Float => new LevelValue { Number = Convert.ToSingle(reader.Value) },
                var token => throw new JsonSerializationException(
                    $"a level value is a number or a script name, not {token}"),
            };
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var levelValue = (LevelValue)value;

            if (levelValue.Script != null)
            {
                writer.WriteValue(levelValue.Script);
            }
            else
            {
                writer.WriteValue(levelValue.Number);
            }
        }
    }
}
