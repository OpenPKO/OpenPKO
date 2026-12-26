namespace OpenPKO.Client.Messages.Guild.Data
{
    public record GuildSummary(int GuildId, string GuildName, string Motto, string LeaderName, int MemberMax,
        long Experience, int Level);
}
