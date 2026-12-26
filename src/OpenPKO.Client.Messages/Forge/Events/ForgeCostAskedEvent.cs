using Top.Client.Messages.Forge.Data;

namespace Top.Client.Messages.Forge.Events
{
    public record ForgeCostAskedEvent(ForgeKind Kind, int Cost) : IServerEvent;
}
