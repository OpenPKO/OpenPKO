using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Features.Play.Steps;

public class StopStep : IParsableStep<StopStep>
{
    public static string Usage => "stop";

    public static string Description => "ask the server to end the current move or fight, as a ground click does " +
        "during an action. Does not wait";

    public static StopStep Parse(StepArguments arguments)
    {
        return new StopStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();
        session.Send(new StopMoveCommand());

        return StepResult.Done("the stop is sent");
    }
}
