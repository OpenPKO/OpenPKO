using Top.Contracts;

namespace Top.Client.Messages.Repair.Commands
{
    public record RepairEquippedItemCommand(uint WorldId, int Handle, EquipmentSlot Slot) : IServerCommand;
}
