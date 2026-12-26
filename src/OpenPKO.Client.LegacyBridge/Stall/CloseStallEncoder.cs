using System;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
{
    public static class CloseStallEncoder
    {
        public static void Encode(CloseStallCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new StallCloseRequest().Write(packet);
        }
    }
}
