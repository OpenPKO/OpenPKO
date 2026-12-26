using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Features.Skills.Steps;

public class StopStateStep(int stateId) : IParsableStep<StopStateStep>
{
    public static string Usage => "stop-state <state id>";

    public static string Description =>
        "ask the server to remove the state from the own character, as a use of a toggle skill that is on does. " +
        "Does not wait";

    public static StopStateStep Parse(StepArguments arguments)
    {
        return new StopStateStep(arguments.ReadNumber(0, byte.MaxValue, "state id"));
    }

    public StepResult Run(ScenarioSession session)
    {
        var character = session.GetState<PlayState>().RequireCharacter();

        session.Send(new RemoveSkillStateCommand(character.WorldId, stateId));

        return StepResult.Done($"asked to stop state {stateId}");
    }
}
