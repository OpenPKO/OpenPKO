using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record ChangeGuildPermissionCommand(uint CharacterId, GuildPermissions Permission) : IServerCommand;
}
