namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record KickGuildMemberCommand(uint CharacterId) : IServerCommand;
}
