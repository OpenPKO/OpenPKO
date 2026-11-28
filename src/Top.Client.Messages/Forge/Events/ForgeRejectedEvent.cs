using Top.Client.Messages.Forge.Data;

namespace Top.Client.Messages.Forge.Events
{
    public record ForgeRejectedEvent(ForgeKind Kind) : IServerEvent;
}
