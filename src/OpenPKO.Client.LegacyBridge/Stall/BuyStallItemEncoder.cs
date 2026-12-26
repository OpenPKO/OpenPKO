using System;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
{
    public static class BuyStallItemEncoder
    {
        public static void Encode(BuyStallItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new StallBuyRequest(command.SellerId, (byte)command.Slot, (byte)Math.Clamp(command.Count, 0, byte.MaxValue),
                (byte)command.BagSlot).Write(packet);
        }
    }
}
