using System;
using Top.Client.Messages.Boats.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Boats
{
    public static class RequestBoatInfoEncoder
    {
        public static void Encode(RequestBoatInfoCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatInfoRequest().Write(packet);
        }
    }
}
