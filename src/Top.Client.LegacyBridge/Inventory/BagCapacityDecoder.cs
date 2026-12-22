using System;
using Top.Client.Messages;
using Top.Client.Messages.Inventory.Events;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Inventory
{
    public static class BagCapacityDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sync = KitbagCapacitySync.Read(packet);

            return new BagCapacityChangedEvent(sync.WorldId, sync.Capacity);
        }
    }
}
