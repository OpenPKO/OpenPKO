using System;
using System.Globalization;
using Godot;

namespace OpenPKO.Client.UI.Theming;

public static class ColorExpression
{
    public static Color Evaluate(string text, Func<string, Color> resolveReference)
    {
        var reader = new Reader(text, resolveReference);
        var color = reader.ReadColor();

        reader.ExpectEnd();

        return color;
    }

    private class Reader(string text, Func<string, Color> resolveReference)
    {
        private int _position;

        public Color ReadColor()
        {
            SkipSpaces();

            if (TrySkip('{'))
            {
                var end = text.IndexOf('}', _position);

                if (end < 0)
                {
                    throw CreateError("a reference has no closing }");
                }

                var name = text[_position..end].Trim();

                _position = end + 1;

                return resolveReference(name);
            }

            if (Peek() == '#')
            {
                var start = _position++;

                while (_position < text.Length && char.IsAsciiHexDigit(text[_position]))
                {
                    _position++;
                }

                var hex = text[start.._position];

                return hex.Length is 7 or 9 ? Color.FromHtml(hex) : throw CreateError($"{hex} is not a hex color");
            }

            var nameStart = _position;

            while (_position < text.Length && char.IsAsciiLetter(text[_position]))
            {
                _position++;
            }

            var function = text[nameStart.._position];

            Expect('(');

            var color = function switch
            {
                "alpha" => ReadColor() with { A = ReadFractionArgument() },
                "mix" => Mix(ReadColor(), ReadColorArgument(), ReadFractionArgument()),
                "lighten" => OkLab.AddLightness(ReadColor(), ReadNumberArgument()),
                "darken" => OkLab.AddLightness(ReadColor(), -ReadNumberArgument()),
                _ => throw CreateError($"\"{function}\" is not a color function: alpha, mix, lighten or darken")
            };

            Expect(')');

            return color;
        }

        public float ReadFraction()
        {
            var value = ReadNumber();

            return value is >= 0 and <= 1 ? value : throw CreateError($"{value} is not from 0 to 1");
        }

        public bool TrySkip(char character)
        {
            SkipSpaces();

            if (Peek() != character)
            {
                return false;
            }

            _position++;

            return true;
        }

        public void ExpectEnd()
        {
            SkipSpaces();

            if (_position < text.Length)
            {
                throw CreateError($"\"{text[_position..]}\" is not expected after the color");
            }
        }

        private static Color Mix(Color first, Color second, float amount)
        {
            return second.Lerp(first, amount) with { A = 1 };
        }

        private Color ReadColorArgument()
        {
            Expect(',');

            return ReadColor();
        }

        private float ReadFractionArgument()
        {
            Expect(',');

            return ReadFraction();
        }

        private float ReadNumberArgument()
        {
            Expect(',');

            return ReadNumber();
        }

        private float ReadNumber()
        {
            SkipSpaces();

            var start = _position;

            while (_position < text.Length && (char.IsAsciiDigit(text[_position]) || text[_position] is '.' or '-'))
            {
                _position++;
            }

            return float.TryParse(text[start.._position], NumberStyles.Float, CultureInfo.InvariantCulture,
                out var value)
                ? value
                : throw CreateError($"\"{text[start.._position]}\" is not a number");
        }

        private void Expect(char character)
        {
            if (!TrySkip(character))
            {
                throw CreateError($"{character} is expected at position {_position + 1}");
            }
        }

        private char Peek()
        {
            return _position < text.Length ? text[_position] : '\0';
        }

        private void SkipSpaces()
        {
            while (_position < text.Length && char.IsWhiteSpace(text[_position]))
            {
                _position++;
            }
        }

        private FormatException CreateError(string reason)
        {
            return new FormatException($"\"{text}\": {reason}");
        }
    }

    private static class OkLab
    {
        public static Color AddLightness(Color color, float amount)
        {
            var linear = color.SrgbToLinear();
            var l = MathF.Cbrt(0.4122214708f * linear.R + 0.5363325363f * linear.G + 0.0514459929f * linear.B);
            var m = MathF.Cbrt(0.2119034982f * linear.R + 0.6806995451f * linear.G + 0.1073969566f * linear.B);
            var s = MathF.Cbrt(0.0883024619f * linear.R + 0.2817188376f * linear.G + 0.6299787005f * linear.B);

            var lightness = Math.Clamp(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s + amount, 0, 1);
            var a = 1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s;
            var b = 0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s;

            l = Cube(lightness + 0.3963377774f * a + 0.2158037573f * b);
            m = Cube(lightness - 0.1055613458f * a - 0.0638541728f * b);
            s = Cube(lightness - 0.0894841775f * a - 1.2914855480f * b);

            return new Color(
                Math.Clamp(4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s, 0, 1),
                Math.Clamp(-1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s, 0, 1),
                Math.Clamp(-0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s, 0, 1),
                color.A).LinearToSrgb();
        }

        private static float Cube(float value)
        {
            return value * value * value;
        }
    }
}
