using System;
using Top.Client.Messages.Ships.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
{
    public static class SelectDockShipEncoder
    {
        public static void Encode(SelectDockShipCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatSelectRequest(command.NpcId, checked((byte)command.ListType), checked((byte)command.ShipIndex))
                .Write(packet);
        }
    }
}
