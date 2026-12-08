using System;
using Top.Client.Messages.Stall.Commands;
using Top.Legacy.Protocol.Messages.Stall;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Stall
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
