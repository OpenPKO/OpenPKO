using System;
using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Cli.Features.Guild.Steps;

public class ApproveGuildApplicantStep(string applicantName, TimeSpan timeLimit)
    : IParsableStep<ApproveGuildApplicantStep>
{
    public static string Usage => "guild-approve <name> [timeout]";

    public static string Description =>
        "ask for the applicant list, wait for it and approve the applicant with that name";

    public static ApproveGuildApplicantStep Parse(StepArguments arguments)
    {
        return new ApproveGuildApplicantStep(arguments.ReadText(0), arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Events.RemoveAll(serverEvent => serverEvent is GuildDetailsReceivedEvent);
        session.Send(new ListGuildApplicantsCommand());

        GuildDetailsReceivedEvent? listed = null;

        session.WaitUntil(timeLimit, nameof(GuildDetailsReceivedEvent), () =>
            (listed = (GuildDetailsReceivedEvent?)session.Events.Take(serverEvent =>
                serverEvent is GuildDetailsReceivedEvent)) != null);

        var applicant = listed!.Applicants.FirstOrDefault(applicant => applicant.Name == applicantName) ??
            throw new StepFailedException($"the guild has no applicant named {applicantName}, only: " +
                string.Join(", ", listed.Applicants.Select(applicant => applicant.Name)));

        session.Send(new ApproveGuildApplicantCommand(applicant.CharacterId));

        return StepResult.Done($"approved {applicantName}");
    }
}
