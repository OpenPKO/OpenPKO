namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record DisbandGuildCommand(string Password) : IServerCommand;
}
