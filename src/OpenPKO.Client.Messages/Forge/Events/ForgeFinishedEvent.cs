using OpenPKO.Client.Messages.Forge.Data;

namespace OpenPKO.Client.Messages.Forge.Events
{
    public record ForgeFinishedEvent(uint CharacterId, ForgeKind Kind, ForgeOutcome Outcome)
        : IServerEvent;
}
