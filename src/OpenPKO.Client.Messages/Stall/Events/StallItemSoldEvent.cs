namespace Top.Client.Messages.Stall.Events
{
    public record StallItemSoldEvent(uint SellerId, int Slot, int Count) : IServerEvent;
}
