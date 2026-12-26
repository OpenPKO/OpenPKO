namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record WithdrawVaultGoldCommand(int Gold) : IServerCommand;
}
