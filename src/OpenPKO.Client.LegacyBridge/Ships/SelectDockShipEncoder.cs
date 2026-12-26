using System;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Ships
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
