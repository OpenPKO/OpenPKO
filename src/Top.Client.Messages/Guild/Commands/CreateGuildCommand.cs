namespace Top.Client.Messages.Guild.Commands
{
    public record CreateGuildCommand(string GuildName, string Password) : IServerCommand;
}
