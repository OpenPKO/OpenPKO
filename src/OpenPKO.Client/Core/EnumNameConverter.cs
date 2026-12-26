using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenPKO.Client.Core;

internal class EnumNameConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsEnum;
    }

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        return (JsonConverter)Activator.CreateInstance(typeof(EnumNameConverter<>).MakeGenericType(typeToConvert))!;
    }
}

internal class EnumNameConverter<T> : JsonConverter<T> where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String
            && reader.GetString() is { } name
            && Enum.IsDefined(typeof(T), name))
        {
            return Enum.Parse<T>(name);
        }

        if (reader.TokenType == JsonTokenType.Number
            && reader.TryGetInt64(out var number)
            && (T)Enum.ToObject(typeof(T), number) is var value
            && Enum.IsDefined(value))
        {
            return value;
        }

        throw new JsonException($"{typeof(T).Name} does not define the saved value");
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
