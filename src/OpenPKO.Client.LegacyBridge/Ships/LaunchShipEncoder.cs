using System;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Ships
{
    public static class LaunchShipEncoder
    {
        public static void Encode(LaunchShipCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatLaunchRequest(command.NpcId, checked((byte)command.ShipIndex)).Write(packet);
        }
    }
}
