namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildMemberRemovedEvent(uint CharacterId) : IServerEvent;
}
