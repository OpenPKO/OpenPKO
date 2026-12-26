using OpenPKO.Client.Cli.Core;

namespace OpenPKO.Client.Cli.Features.Party.Steps;

public class DeclineStep : IParsableStep<DeclineStep>
{
    public static string Usage => "decline";

    public static string Description => "decline the newest open invite: a party invite, a fight invite or a trade request";

    public static DeclineStep Parse(StepArguments arguments)
    {
        return new DeclineStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        return StepResult.Done($"declined {session.GetState<InviteState>().Answer(isAccepted: false)}");
    }
}
