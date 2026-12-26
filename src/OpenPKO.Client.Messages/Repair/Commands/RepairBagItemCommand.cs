namespace OpenPKO.Client.Messages.Repair.Commands
{
    public record RepairBagItemCommand(uint WorldId, int Handle, int BagSlot) : IServerCommand;
}
