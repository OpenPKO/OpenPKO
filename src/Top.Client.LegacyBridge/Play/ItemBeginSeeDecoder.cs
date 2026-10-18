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
        private const int EventRecordIdMask = 0x0FFF;

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var seen = ItemBeginSee.Read(packet);
            var sceneEventId = seen.Event.EventId & EventRecordIdMask;
            var sceneEvent = sceneEventId == 0 ? null : new SceneEvent(sceneEventId, seen.Event.EventName);

            return new GroundItemAppearedEvent(seen.WorldId, seen.Handle, seen.ItemId,
                MapPointMapper.ToMapPoint(seen.Position), sceneEvent);
        }
    }
}
