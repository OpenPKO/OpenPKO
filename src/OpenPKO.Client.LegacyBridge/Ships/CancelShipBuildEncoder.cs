using System;
using Top.Client.Messages.Ships.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
{
    public static class CancelShipBuildEncoder
    {
        public static void Encode(CancelShipBuildCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatCancelRequest().Write(packet);
        }
    }
}
