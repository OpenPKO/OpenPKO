using System;
using System.Globalization;
using Newtonsoft.Json;

namespace OpenPKO.Contracts
{
    [JsonConverter(typeof(HexConverter))]
    public struct Rgb
    {
        public byte R;
        public byte G;
        public byte B;

        public Rgb(byte r, byte g, byte b)
        {
            R = r;
            G = g;
            B = b;
        }

        private class HexConverter : JsonConverter<Rgb>
        {
            private const int HexLength = 7;

            public override void WriteJson(JsonWriter writer, Rgb value, JsonSerializer serializer)
            {
                writer.WriteValue($"#{value.R:X2}{value.G:X2}{value.B:X2}");
            }

            public override Rgb ReadJson(JsonReader reader, Type objectType, Rgb existingValue, bool hasExistingValue,
                JsonSerializer serializer)
            {
                var hex = reader.Value as string;

                if (hex == null || hex.Length != HexLength || hex[0] != '#'
                    || !int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                        out var value))
                {
                    throw new JsonSerializationException($"the color '{reader.Value}' is not a #RRGGBB hex string");
                }

                return new Rgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            }
        }
    }
}
