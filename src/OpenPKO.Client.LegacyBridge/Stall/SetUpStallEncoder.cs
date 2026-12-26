using System;
using System.Linq;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
{
    public static class SetUpStallEncoder
    {
        public static void Encode(SetUpStallCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new StallAllDataRequest(command.Name, command.Items
                .Select(item => new StallGoods((byte)item.Slot, (uint)Math.Clamp(item.Price, 0, uint.MaxValue),
                    (byte)Math.Clamp(item.Count, 0, byte.MaxValue), (byte)item.BagSlot))
                .ToArray()).Write(packet);
        }
    }
}
