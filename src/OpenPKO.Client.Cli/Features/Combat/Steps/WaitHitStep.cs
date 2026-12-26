using System;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Combat.Steps;

public class WaitHitStep(string actorName, TimeSpan timeLimit) : IParsableStep<WaitHitStep>
{
    public static string Usage => "wait-hit <name> [timeout]";

    public static string Description => "wait for a hit on an actor with that name, also on the own character";

    public static WaitHitStep Parse(StepArguments arguments)
    {
        return new WaitHitStep(arguments.ReadText(0), arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        var character = session.GetState<PlayState>().RequireCharacter();
        var sight = session.GetState<SightState>();
        IServerEvent? arrived = null;

        session.WaitUntil(timeLimit, $"hit on {actorName}", () => (arrived = session.Events.TakeWithOlder(
            serverEvent => serverEvent is CharacterHitEvent hit &&
                (hit.WorldId == character.WorldId ? character.Name : sight.FindName(hit.WorldId)) == actorName)) !=
            null);

        return StepResult.Done($"{ValueText.FromEvent(arrived!)} arrived");
    }
}
