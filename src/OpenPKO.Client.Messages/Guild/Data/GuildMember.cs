namespace OpenPKO.Client.Messages.Guild.Data
{
    public record GuildMember(uint CharacterId, string Name, string Job, int Level, bool IsOnline,
        GuildPermissions Permission);
}
