namespace OpenPKO.Client.Messages.Play.Commands
{
    public record FightAnswerCommand(bool IsAccepted) : IServerCommand;
}
