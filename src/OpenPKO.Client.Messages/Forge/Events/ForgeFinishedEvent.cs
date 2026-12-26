using Top.Client.Messages.Forge.Data;

namespace Top.Client.Messages.Forge.Events
{
    public record ForgeFinishedEvent(uint CharacterId, ForgeKind Kind, ForgeOutcome Outcome)
        : IServerEvent;
}
