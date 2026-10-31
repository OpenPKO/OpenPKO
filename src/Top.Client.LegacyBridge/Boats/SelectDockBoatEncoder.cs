using System;
using Top.Client.Messages.Boats.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Boats
{
    public static class SelectDockBoatEncoder
    {
        public static void Encode(SelectDockBoatCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatSelectRequest(command.NpcId, checked((byte)command.ListType), checked((byte)command.BoatIndex))
                .Write(packet);
        }
    }
}
