using Top.Client.Cli.Core;

namespace Top.Client.Cli.Features.Party.Steps;

public class AcceptStep : IParsableStep<AcceptStep>
{
    public static string Usage => "accept";

    public static string Description => "accept the newest open invite: a party invite or a fight invite";

    public static AcceptStep Parse(StepArguments arguments)
    {
        return new AcceptStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        return StepResult.Done($"accepted {session.GetState<InviteState>().Answer(isAccepted: true)}");
    }
}
