using System;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Ships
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
