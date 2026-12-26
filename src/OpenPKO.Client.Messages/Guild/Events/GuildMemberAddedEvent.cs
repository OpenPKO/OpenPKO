using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildMemberAddedEvent(GuildMember Member) : IServerEvent;
}
