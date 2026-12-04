namespace Top.Client.Messages.Guild.Commands
{
    public record ChangeGuildMottoCommand(string Motto) : IServerCommand;
}
