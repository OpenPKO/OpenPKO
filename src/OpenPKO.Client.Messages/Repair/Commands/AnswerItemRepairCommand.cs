namespace OpenPKO.Client.Messages.Repair.Commands
{
    public record AnswerItemRepairCommand(bool IsAccepted) : IServerCommand;
}
