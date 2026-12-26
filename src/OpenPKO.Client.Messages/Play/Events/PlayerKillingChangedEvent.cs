using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Events
{
    public record PlayerKillingChangedEvent(uint WorldId, PlayerKillingFlags Flags) : IServerEvent;
}
