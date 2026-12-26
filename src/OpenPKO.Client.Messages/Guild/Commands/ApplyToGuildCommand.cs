namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record ApplyToGuildCommand(int GuildId) : IServerCommand;
}
