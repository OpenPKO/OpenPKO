using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public record PlayerKillingChangedEvent(uint WorldId, PlayerKillingFlags Flags) : IServerEvent;
}
