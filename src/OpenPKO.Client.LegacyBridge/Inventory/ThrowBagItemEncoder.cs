using System;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class ThrowBagItemEncoder
    {
        public static void Encode(ThrowBagItemCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemThrowRequest(command.WorldId, packetId, checked((short)command.BagSlot),
                checked((short)command.Count), MapPointMapper.ToPacketPoint(command.DropPosition)).Write(packet);
        }
    }
}
