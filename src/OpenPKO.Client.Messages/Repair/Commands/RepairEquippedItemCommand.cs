using OpenPKO.Contracts;

namespace OpenPKO.Client.Messages.Repair.Commands
{
    public record RepairEquippedItemCommand(uint WorldId, int Handle, EquipmentSlot Slot) : IServerCommand;
}
