using System;
using System.Numerics;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Play.Steps;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Features.GroundItems.Steps;

public class PickUpStep(string itemName, TimeSpan timeLimit) : IParsableStep<PickUpStep>
{
    public const float PickUpRange = 7f;

    public static string Usage => "pick-up <item name> [timeout]";

    public static string Description => "walk to the nearest ground item of that name when it is more than 7 m " +
        "away, pick it up and wait for the bag change";

    public static PickUpStep Parse(StepArguments arguments)
    {
        return new PickUpStep(arguments.ReadText(0), arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();
        var worldId = play.RequireCharacter().WorldId;

        if (session.GetState<GroundItemState>().FindNearest(itemName, play.Position) is not { } item)
        {
            throw new StepFailedException($"no ground item {itemName} is in sight");
        }

        if (Vector2.Distance(play.Position, item.Position) > PickUpRange)
        {
            new MoveStep(item.Position, timeLimit).Run(session);
        }

        session.Events.RemoveAll(serverEvent => IsReplyToPick(serverEvent, worldId));
        session.Send(new PickUpItemCommand(worldId, item.WorldId, item.Handle));

        session.WaitForReply<BagChangedEvent, ItemActionFailedEvent>(timeLimit, "bag change or item failure",
            refused => $"the server refused the pick up ({refused.Failure})",
            isDone: changed => IsReplyToPick(changed, worldId));

        return StepResult.Done($"picked up {itemName} {item.WorldId} at {ValueText.FromPoint(item.Position)}");
    }

    private static bool IsReplyToPick(IServerEvent serverEvent, uint worldId)
    {
        return serverEvent switch
        {
            BagChangedEvent changed => changed.WorldId == worldId,
            ItemActionFailedEvent => true,
            _ => false,
        };
    }
}
