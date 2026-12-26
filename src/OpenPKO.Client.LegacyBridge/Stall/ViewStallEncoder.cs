using System;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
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
