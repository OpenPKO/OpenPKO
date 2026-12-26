namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildMemberOnlineChangedEvent(uint CharacterId, bool IsOnline) : IServerEvent;
}
