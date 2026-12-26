using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public record FightAskCommand(FightKind Kind, uint TargetWorldId, int TargetHandle) : IServerCommand;
}
