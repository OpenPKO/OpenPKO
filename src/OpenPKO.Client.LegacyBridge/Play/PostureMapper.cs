using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class PostureMapper
    {
        public static CharacterPosture ToPosture(int pose, int angle, Point position, int height)
        {
            return new CharacterPosture(pose, angle, MapPointMapper.ToMapPoint(position),
                MapPointMapper.ToMeters(height));
        }
    }
}
