using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Features.Guild;

public record GuildRow(uint CharacterId, string Name, string Job, int Level, bool IsOnline, bool IsLeader,
    bool IsPlayer)
{
    public static GuildRow FromMember(GuildMember member, bool isLeader, bool isPlayer)
    {
        return new GuildRow(member.CharacterId, member.Name, member.Job, member.Level, member.IsOnline, isLeader,
            isPlayer);
    }

    public static GuildRow FromApplicant(GuildApplicant applicant)
    {
        return new GuildRow(applicant.CharacterId, applicant.Name, applicant.Job, applicant.Level, true, false, false);
    }
}
