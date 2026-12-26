namespace OpenPKO.Client.Messages.Forge.Commands
{
    public record AnswerForgeCostCommand(bool IsAccepted) : IServerCommand;
}
