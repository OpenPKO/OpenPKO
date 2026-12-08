namespace Top.Client.Messages.Stall.Events
{
    public record StallNameChangedEvent(uint CharacterId, string Name) : IServerEvent;
}
