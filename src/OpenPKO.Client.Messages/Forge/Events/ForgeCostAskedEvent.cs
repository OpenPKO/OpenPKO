using OpenPKO.Client.Messages.Forge.Data;

namespace OpenPKO.Client.Messages.Forge.Events
{
    public record ForgeCostAskedEvent(ForgeKind Kind, int Cost) : IServerEvent;
}
