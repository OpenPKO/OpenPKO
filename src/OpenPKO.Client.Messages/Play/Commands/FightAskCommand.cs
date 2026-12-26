using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Commands
{
    public record FightAskCommand(FightKind Kind, uint TargetWorldId, int TargetHandle) : IServerCommand;
}
