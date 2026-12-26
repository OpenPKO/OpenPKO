using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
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
