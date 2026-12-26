using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Cli.Tests.Features.GroundItems.Steps;

public class PickUpStepTests : ScenarioTest
{
    private const int AppleItemId = 1847;

    private const int GemItemId = 863;

    private static readonly Vector2 PlayerPosition = new(2100f, 2780f);

    [SetUp]
    public void WriteItemTable()
    {
        var path = Path.Combine(ContentFolder, ItemTable.Path);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var stream = File.Create(path);

        new TableFormat().Write(stream, new[]
        {
            new ItemEntry { Id = AppleItemId, Name = "Apple" }, new ItemEntry { Id = GemItemId, Name = "Gem of Rage" },
        });
    }

    [Test]
    public void Pick_up_walks_to_the_nearest_item_of_that_name_sends_the_pick_and_ends_at_the_bag_change()
    {
        EnterWith(Drop(70, AppleItemId, 10f), Drop(71, AppleItemId, 20f), Drop(72, GemItemId, 1f));
        Connection.ReplyTo<MoveCommand>(command =>
            [new CharacterMovedEvent(PlayerId, [command.Path[^1]], MoveStates.Arrive, null)]);
        Connection.ReplyTo<PickUpItemCommand>(_ => [new BagChangedEvent(PlayerId, new BagSync(null, []))]);

        var exitCode = Run("play Observer", "pick-up Apple");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<MoveCommand>().Single().Path,
            Is.EqualTo(new[] { PlayerPosition, PlayerPosition + new Vector2(10f, 0f) }));
        var pick = Connection.Sent.OfType<PickUpItemCommand>().Single();
        Assert.That((pick.WorldId, pick.ItemWorldId, pick.ItemHandle), Is.EqualTo((PlayerId, 70u, 1070)));
        Assert.That(Output.ToString(), Does.Contain("line 2: pick-up Apple: done, picked up Apple 70 at (2110, 2780)"));
    }

    [Test]
    public void Pick_up_of_an_item_in_range_sends_the_pick_with_no_walk()
    {
        EnterWith(Drop(70, AppleItemId, 6.9f));
        Connection.ReplyTo<PickUpItemCommand>(_ => [new BagChangedEvent(PlayerId, new BagSync(null, []))]);

        var exitCode = Run("play Observer", "pick-up Apple");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<MoveCommand>(), Is.Empty);
        Assert.That(Connection.Sent.OfType<PickUpItemCommand>().Single().ItemWorldId, Is.EqualTo(70u));
    }

    [Test]
    public void Pick_up_fails_with_the_reason_the_server_refused_it()
    {
        EnterWith(Drop(70, AppleItemId, 1f));
        Connection.ReplyTo<PickUpItemCommand>(_ => [new ItemActionFailedEvent(ItemActionFailure.Protected)]);

        var exitCode = Run("play Observer", "pick-up Apple");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: pick-up Apple: failed, the server refused the pick up (Protected)"));
    }

    [Test]
    public void Pick_up_fails_when_the_item_of_that_name_went_from_the_ground()
    {
        EnterWith(Drop(70, AppleItemId, 1f), new GroundItemDisappearedEvent(70));

        var exitCode = Run("play Observer", "pick-up Apple");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: pick-up Apple: failed, no ground item Apple is in sight"));
        Assert.That(Connection.Sent.OfType<PickUpItemCommand>(), Is.Empty);
    }

    [Test]
    public void Pick_up_all_sends_a_pick_for_each_item_in_7_m_that_has_no_scene_event()
    {
        EnterWith(Drop(70, AppleItemId, 6.9f), Drop(71, GemItemId, 1f), Drop(72, AppleItemId, 7.1f),
            Drop(73, AppleItemId, 2f, new SceneEvent(1, "Portal")));

        var exitCode = Run("play Observer", "pick-up-all");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<PickUpItemCommand>().Select(pick => pick.ItemWorldId),
            Is.EquivalentTo(new[] { 70u, 71u }));
        Assert.That(Output.ToString(), Does.Contain("line 2: pick-up-all: done, sent 2 picks"));
    }

    [Test]
    public void Pick_up_all_fails_when_no_item_is_in_7_m()
    {
        EnterWith(Drop(70, AppleItemId, 7.1f));

        var exitCode = Run("play Observer", "pick-up-all");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: pick-up-all: failed, no ground item is in 7 m"));
    }

    private void EnterWith(params IServerEvent[] events)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ => [CreateEnteredMap("Observer", PlayerPosition), .. events]);
    }

    private static GroundItemAppearedEvent Drop(uint worldId, int itemId, float distance,
        SceneEvent? sceneEvent = null)
    {
        return new GroundItemAppearedEvent(worldId, (int)worldId + 1000, itemId,
            PlayerPosition + new Vector2(distance, 0f), 0, 1, GroundItemAppearType.Natural, 0, sceneEvent);
    }
}
