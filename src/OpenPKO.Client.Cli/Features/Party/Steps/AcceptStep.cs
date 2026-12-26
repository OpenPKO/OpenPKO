using OpenPKO.Client.Cli.Core;

namespace OpenPKO.Client.Cli.Features.Party.Steps;

public class AcceptStep : IParsableStep<AcceptStep>
{
    public static string Usage => "accept";

    public static string Description => "accept the newest open invite: a party invite, a fight invite or a trade request";

    public static AcceptStep Parse(StepArguments arguments)
    {
        return new AcceptStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        return StepResult.Done($"accepted {session.GetState<InviteState>().Answer(isAccepted: true)}");
    }
}
