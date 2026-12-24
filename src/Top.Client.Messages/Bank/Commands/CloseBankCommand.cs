namespace Top.Client.Messages.Bank.Commands
{
    public record CloseBankCommand(uint WorldId) : IServerCommand;
}
