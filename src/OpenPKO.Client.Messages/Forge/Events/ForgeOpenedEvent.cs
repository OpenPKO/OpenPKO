using OpenPKO.Client.Messages.Forge.Data;

namespace OpenPKO.Client.Messages.Forge.Events
{
    public record ForgeOpenedEvent(ForgeKind Kind) : IServerEvent;
}
