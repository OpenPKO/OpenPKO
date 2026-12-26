using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record GuildMemberAddedEvent(GuildMember Member) : IServerEvent;
}
