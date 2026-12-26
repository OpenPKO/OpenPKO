using System;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class MoveBagItemEncoder
    {
        public static void Encode(MoveBagItemCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemMoveRequest(command.WorldId, packetId, checked((short)command.SourceSlot),
                checked((short)command.Count), checked((short)command.DestinationSlot)).Write(packet);
        }
    }
}
