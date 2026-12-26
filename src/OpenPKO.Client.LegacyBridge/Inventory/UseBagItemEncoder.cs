using System;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class UseBagItemEncoder
    {
        public static void Encode(UseBagItemCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemUseRequest(command.WorldId, packetId, checked((short)command.BagSlot), ItemUseRequest.NoTargetItem)
                .Write(packet);
        }
    }
}
