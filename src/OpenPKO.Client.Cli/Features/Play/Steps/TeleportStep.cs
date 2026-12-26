using System;
using System.Globalization;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Chat;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Play.Steps;

public class TeleportStep(int x, int z, string mapName, TimeSpan timeLimit) : IParsableStep<TeleportStep>
{
    public static string Usage => "teleport <x> <z> <map> [timeout]";

    public static string Description => "send the GM move to the point on the map and wait until the map is entered";

    public static TeleportStep Parse(StepArguments arguments)
    {
        return new TeleportStep(arguments.ReadWholeMeters(0), arguments.ReadWholeMeters(1), arguments.ReadText(2),
            arguments.ReadTimeLimit(3));
    }

    public StepResult Run(ScenarioSession session)
    {
        var state = session.GetState<PlayState>();

        state.RequireCharacter();

        session.Events.RemoveAll(serverEvent => serverEvent is MapEnteredEvent or BeginPlayFailedEvent);
        session.GetState<ChatState>().SayAfterInterval(session,
            string.Create(CultureInfo.InvariantCulture, $"&move {x},{z},{mapName}"));

        var entered = session.WaitForReply<MapEnteredEvent, BeginPlayFailedEvent>(timeLimit, "map entry",
            failed => $"the server refused the teleport with code {failed.Code}");

        return StepResult.Done($"entered {entered.MapName} at {ValueText.FromPoint(state.Position)}");
    }
}
