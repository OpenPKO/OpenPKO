using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Guild.Commands;

namespace OpenPKO.Client.Cli.Features.Guild.Steps;

public class KickGuildMemberStep(string memberName) : IParsableStep<KickGuildMemberStep>
{
    public static string Usage => "guild-kick <name>";

    public static string Description => "kick the guild member with that name. Does not wait";

    public static KickGuildMemberStep Parse(StepArguments arguments)
    {
        return new KickGuildMemberStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();
        var guild = session.GetState<GuildState>();
        var member = guild.RequireMember(memberName);

        if (member.Name == player.Name)
        {
            throw new StepFailedException($"{player.Name} cannot kick itself, use the guild window to leave");
        }

        if (guild.IsLeader(member))
        {
            throw new StepFailedException($"{memberName} leads the guild and cannot be kicked");
        }

        session.Send(new KickGuildMemberCommand(member.CharacterId));

        return StepResult.Done($"kicked {memberName} from the guild");
    }
}
