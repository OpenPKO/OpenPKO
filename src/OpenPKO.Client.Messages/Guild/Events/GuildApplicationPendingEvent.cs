namespace Top.Client.Messages.Guild.Events
{
    public record GuildApplicationPendingEvent(string PendingGuildName) : IServerEvent;
}
