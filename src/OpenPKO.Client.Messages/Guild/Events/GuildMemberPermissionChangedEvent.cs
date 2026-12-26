using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record GuildMemberPermissionChangedEvent(uint CharacterId, GuildPermissions Permission) : IServerEvent;
}
