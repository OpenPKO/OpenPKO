using System;
using System.Linq;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Forge
{
    public static class SubmitForgeItemsEncoder
    {
        private const ushort ItemCountPerCell = 1;

        public static void Encode(SubmitForgeItemsCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemForgeAskRequest(ForgeKindMapper.ToForgeType(command.Kind), command.BagSlots
                    .Select(bagSlot =>
                        new ItemForgeGroup([new ItemForgeCell(checked((ushort)bagSlot), ItemCountPerCell)]))
                    .ToArray())
                .Write(packet);
        }

        public static void Encode(CancelForgeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            ItemForgeAskRequest.Cancel().Write(packet);
        }
    }
}
