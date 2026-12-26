namespace Top.Client.Messages.Guild.Events
{
    public record GuildMemberRemovedEvent(uint CharacterId) : IServerEvent;
}
