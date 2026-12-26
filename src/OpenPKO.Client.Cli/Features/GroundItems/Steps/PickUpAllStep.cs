using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Features.GroundItems.Steps;

public class PickUpAllStep : IParsableStep<PickUpAllStep>
{
    public static string Usage => "pick-up-all";

    public static string Description => "send a pick for each ground item with no scene event in 7 m. Does not wait";

    public static PickUpAllStep Parse(StepArguments arguments)
    {
        return new PickUpAllStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();
        var worldId = play.RequireCharacter().WorldId;
        var items = session.GetState<GroundItemState>().FindInRange(play.Position, PickUpStep.PickUpRange);

        if (items.Count == 0)
        {
            throw new StepFailedException("no ground item is in 7 m");
        }

        foreach (var item in items)
        {
            session.Send(new PickUpItemCommand(worldId, item.WorldId, item.Handle));
        }

        return StepResult.Done($"sent {items.Count} picks, items {string.Join(", ", items.Select(item => item.ItemId))}");
    }
}
