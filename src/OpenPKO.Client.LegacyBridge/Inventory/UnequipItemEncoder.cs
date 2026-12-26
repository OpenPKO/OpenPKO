using System;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class UnequipItemEncoder
    {
        public static void Encode(UnequipItemCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemUnfixRequest(command.WorldId, packetId, checked((byte)command.Slot),
                checked((short)command.BagSlot)).Write(packet);
        }
    }
}
