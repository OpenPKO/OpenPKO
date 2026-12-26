using System;
using System.Numerics;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge
{
    public static class MapPointMapper
    {
        private const float CentimetersPerMeter = 100f;

        public static Vector2 ToMapPoint(Point packetPoint)
        {
            return new Vector2(packetPoint.X, packetPoint.Y) / CentimetersPerMeter;
        }

        public static float ToMeters(int centimeters)
        {
            return centimeters / CentimetersPerMeter;
        }

        public static Point ToPacketPoint(Vector2 mapPoint)
        {
            return new Point(ToWholeCentimeters(mapPoint.X), ToWholeCentimeters(mapPoint.Y));
        }

        public static int ToWholeCentimeters(float meters)
        {
            return (int)MathF.Round(meters * CentimetersPerMeter, MidpointRounding.AwayFromZero);
        }
    }
}
