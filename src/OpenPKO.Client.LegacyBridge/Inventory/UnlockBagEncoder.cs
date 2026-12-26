using System;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class UnlockBagEncoder
    {
        public static void Encode(UnlockBagCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new KitbagUnlockRequest(command.Code).Write(packet);
        }
    }
}
