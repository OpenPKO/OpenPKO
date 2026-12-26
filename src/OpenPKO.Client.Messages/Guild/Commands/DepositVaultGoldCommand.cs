namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record DepositVaultGoldCommand(int Gold) : IServerCommand;
}
