using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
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
