using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildMemberPermissionChangedEvent(uint CharacterId, GuildPermissions Permission) : IServerEvent;
}
