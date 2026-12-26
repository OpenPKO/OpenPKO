namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record RequestVaultLogPageCommand(uint WorldId, int EntryCount) : IServerCommand;
}
