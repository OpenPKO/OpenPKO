using System;
using System.Globalization;
using Newtonsoft.Json;

namespace OpenPKO.Contracts
{
    [JsonConverter(typeof(HexConverter))]
    public struct Rgba
    {
        public byte R;
        public byte G;
        public byte B;
        public byte A;

        public Rgba(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        private class HexConverter : JsonConverter<Rgba>
        {
            private const int HexLength = 9;

            public override void WriteJson(JsonWriter writer, Rgba value, JsonSerializer serializer)
            {
                writer.WriteValue($"#{value.R:X2}{value.G:X2}{value.B:X2}{value.A:X2}");
            }

            public override Rgba ReadJson(JsonReader reader, Type objectType, Rgba existingValue,
                bool hasExistingValue, JsonSerializer serializer)
            {
                var hex = reader.Value as string;

                if (hex == null || hex.Length != HexLength || hex[0] != '#'
                    || !uint.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                        out var value))
                {
                    throw new JsonSerializationException($"the color '{reader.Value}' is not a #RRGGBBAA hex string");
                }

                return new Rgba((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
            }
        }
    }
}
