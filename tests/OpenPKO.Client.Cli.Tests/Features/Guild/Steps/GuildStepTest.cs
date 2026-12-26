using System.Numerics;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Tests.Features.Guild.Steps;

public abstract class GuildStepTest : ScenarioTest
{
    protected const uint LeaderId = 15;

    protected const uint MemberId = 16;

    protected static readonly GuildMember Leader = new(LeaderId, "Observer", "Crusader", 55, true,
        (GuildPermissions)0xFFFFFFFF);

    protected static readonly GuildMember Member = new(MemberId, "T1", "Newbie", 40, true, GuildPermissions.Speak);

    protected void EnterWorldWith(params IServerEvent[] events)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ => [CreateEnteredMap("Observer", Vector2.Zero), .. events]);
    }

    protected static GuildMemberPageReceivedEvent Listed(uint leaderId, params GuildMember[] members)
    {
        return new GuildMemberPageReceivedEvent(0, new GuildHeader(1, "Test", leaderId), members, IsLastPage: true);
    }
}
