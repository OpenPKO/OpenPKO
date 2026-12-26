using System;
using OpenPKO.Client.LegacyBridge.Inventory;
using OpenPKO.Client.Messages.Repair.Commands;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Repair
{
    public static class RepairItemEncoder
    {
        public static void Encode(RepairBagItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemRepairAskRequest(command.WorldId, unchecked((uint)command.Handle), ItemRepairAskRequest.BagPlace,
                checked((byte)command.BagSlot)).Write(packet);
        }

        public static void Encode(RepairEquippedItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemRepairAskRequest(command.WorldId, unchecked((uint)command.Handle),
                ItemRepairAskRequest.EquipmentPlace, EquipmentMapper.ToLinkId(command.Slot)).Write(packet);
        }
    }
}
