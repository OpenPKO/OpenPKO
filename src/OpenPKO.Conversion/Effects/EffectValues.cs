using System;
using System.Numerics;
using OpenPKO.Contracts;
using OpenPKO.Legacy.MindPower;

namespace OpenPKO.Conversion.Effects
{
    /// <summary>
    /// The effect file forms of the original vector and color values.
    /// </summary>
    internal static class EffectValues
    {
        private const float ChannelMax = 255f;

        public static Float3 ToFloat3(Vector3 vector)
        {
            return new Float3(vector.X, vector.Y, vector.Z);
        }

        public static Rgba ToRgba(RgbaF color)
        {
            return new Rgba(ToChannel(color.R), ToChannel(color.G), ToChannel(color.B), ToChannel(color.A));
        }

        private static byte ToChannel(float value)
        {
            return (byte)Math.Clamp(MathF.Round(value * ChannelMax, MidpointRounding.AwayFromZero), 0, ChannelMax);
        }
    }
}
