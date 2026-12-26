namespace Top.Client.Messages.Stall.Commands
{
    public record BuyStallItemCommand(uint SellerId, int Slot, int Count, int BagSlot) : IServerCommand;
}
