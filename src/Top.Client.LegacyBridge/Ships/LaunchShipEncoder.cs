using System;
using Top.Client.Messages.Ships.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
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
