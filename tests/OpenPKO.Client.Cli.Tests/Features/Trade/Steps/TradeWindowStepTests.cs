using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Cli.Tests.Features.Trade.Steps;

public class TradeWindowStepTests : ScenarioTest
{
    private const uint AnneId = 52;

    private static readonly BagItem Potion = new(850, 0, 3, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
        new Dictionary<CharacterStat, float>());

    [Test]
    public void Trade_put_puts_the_bag_item_in_the_trade_slot_for_the_partner()
    {
        EnterTrade();

        var exitCode = Run("play Observer", "trade-put 5 17 3");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<PutTradeItemCommand>().Single(),
            Is.EqualTo(new PutTradeItemCommand(TradeKind.Character, AnneId, 17, 5, 3)));
    }

    [Test]
    public void Trade_take_takes_the_own_item_back_to_its_bag_slot()
    {
        EnterTrade(new TradeItemAddedEvent(PlayerId, 2, 5, Potion), new TradeItemAddedEvent(AnneId, 3, 9, Potion));

        var exitCode = Run("play Observer", "trade-take 2");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<TakeTradeItemCommand>().Single(),
            Is.EqualTo(new TakeTradeItemCommand(TradeKind.Character, AnneId, 2, 5)));
    }

    [Test]
    public void Trade_take_fails_for_a_slot_with_no_own_item()
    {
        EnterTrade(new TradeItemAddedEvent(AnneId, 3, 9, Potion), new TradeItemAddedEvent(PlayerId, 4, 5, Potion),
            new TradeItemRemovedEvent(PlayerId, 4, 5));

        Assert.That(Run("play Observer", "trade-take 4"), Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: trade-take 4: failed, trade slot 4 has no own item"));
        Assert.That(Connection.Sent.OfType<TakeTradeItemCommand>(), Is.Empty);
    }

    [Test]
    public void Trade_gold_lock_and_confirm_send_their_commands_to_the_partner()
    {
        EnterTrade();

        var exitCode = Run("play Observer", "trade-gold 1500", "lock-trade", "confirm-trade");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.Where(command =>
            command is SetTradeGoldCommand or LockTradeCommand or ConfirmTradeCommand), Is.EqualTo(new IServerCommand[]
        {
            new SetTradeGoldCommand(TradeKind.Character, AnneId, 1500),
            new LockTradeCommand(TradeKind.Character, AnneId),
            new ConfirmTradeCommand(TradeKind.Character, AnneId),
        }));
    }

    [Test]
    public void The_trade_steps_fail_after_the_trade_result()
    {
        EnterTrade(new TradeFinishedEvent(true));

        var exitCode = Run("play Observer", "lock-trade");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: lock-trade: failed, no trade is open"));
    }

    private void EnterTrade(params IServerEvent[] events)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), new TradeStartedEvent(TradeKind.Character, PlayerId, AnneId),
            .. events,
        ]);
    }
}
