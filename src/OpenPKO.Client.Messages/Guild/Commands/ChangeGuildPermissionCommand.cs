using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Commands
{
    public record ChangeGuildPermissionCommand(uint CharacterId, GuildPermissions Permission) : IServerCommand;
}
