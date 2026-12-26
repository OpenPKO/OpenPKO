using Top.Client.Messages.Play.Data;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
