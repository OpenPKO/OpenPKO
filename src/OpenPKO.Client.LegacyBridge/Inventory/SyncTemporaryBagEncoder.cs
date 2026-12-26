using System;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class SyncTemporaryBagEncoder
    {
        public static void Encode(SyncTemporaryBagCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TemporaryKitbagSyncRequest().Write(packet);
        }
    }
}
