namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record ChangeGuildMottoCommand(string Motto) : IServerCommand;
}
