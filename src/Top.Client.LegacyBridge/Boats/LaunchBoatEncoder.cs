using System;
using Top.Client.Messages.Boats.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Boats
{
    public static class LaunchBoatEncoder
    {
        public static void Encode(LaunchBoatCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatLaunchRequest(command.NpcId, checked((byte)command.BoatIndex)).Write(packet);
        }
    }
}
