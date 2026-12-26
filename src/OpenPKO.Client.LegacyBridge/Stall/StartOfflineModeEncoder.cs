using System;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
{
    public static class StartOfflineModeEncoder
    {
        public static void Encode(StartOfflineModeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new OfflineModeRequest().Write(packet);
        }
    }
}
