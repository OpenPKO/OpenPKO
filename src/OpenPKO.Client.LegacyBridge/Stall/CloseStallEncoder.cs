using System;
using Top.Client.Messages.Stall.Commands;
using Top.Legacy.Protocol.Messages.Stall;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Stall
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
