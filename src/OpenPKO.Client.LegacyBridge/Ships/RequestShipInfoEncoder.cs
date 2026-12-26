using System;
using Top.Client.Messages.Ships.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
{
    public static class RequestShipInfoEncoder
    {
        public static void Encode(RequestShipInfoCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatInfoRequest().Write(packet);
        }
    }
}
