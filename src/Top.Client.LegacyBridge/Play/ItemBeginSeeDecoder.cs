using System;
using Top.Client.Messages;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class ItemBeginSeeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var seen = ItemBeginSee.Read(packet);

            return new GroundItemAppearedEvent(seen.WorldId, seen.Handle, seen.ItemId,
                MapPointMapper.ToMapPoint(seen.Position), seen.Angle, seen.Count,
                (GroundItemAppearType)seen.AppearType, unchecked((uint)seen.SourceId),
                SceneEventMapper.ToSceneEvent(seen.Event));
        }
    }
}
