using System;
using Top.Client.Messages.Stall.Commands;
using Top.Legacy.Protocol.Messages.Stall;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Stall
{
    public static class ViewStallEncoder
    {
        public static void Encode(ViewStallCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new StallOpenRequest(command.SellerId).Write(packet);
        }
    }
}
