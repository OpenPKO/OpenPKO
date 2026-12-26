using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class TemporaryBagSyncDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new TemporaryBagChangedEvent(BagSyncMapper.ToBagSync(TemporaryKitbagSyncReply.Read(packet).Kitbag));
        }
    }
}
