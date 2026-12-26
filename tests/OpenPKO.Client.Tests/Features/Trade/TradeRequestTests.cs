using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Tests.Features.Trade;

public class TradeRequestTests
{
    private const uint AnneId = 42;

    private static readonly Vector2 AnnePosition = new(100f, 100f);

    private TradeRequest _request;

    [SetUp]
    public void CreateRequest()
    {
        _request = new TradeRequest();
    }

    [Test]
    public void Start_for_a_player_within_8_meters_asks_to_trade_at_once()
    {
        var step = _request.Start(AnneId, new Vector2(100f, 108f), AnnePosition);

        Assert.That(step.Request, Is.EqualTo(new RequestTradeCommand(TradeKind.Character, AnneId)));
        Assert.That(step.WalkTarget, Is.Null);
    }

    [Test]
    public void Start_for_a_player_further_than_8_meters_walks_to_6_meters_from_it_on_the_side_of_the_player()
    {
        var step = _request.Start(AnneId, new Vector2(100f, 120f), AnnePosition);

        Assert.That(step.Request, Is.Null);
        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(100f, 106f)));
    }

    [Test]
    public void A_walk_to_a_player_asks_for_nothing_while_the_player_is_further_than_8_meters()
    {
        WalkToAnne();

        var step = _request.Update(new Vector2(100f, 109f), true, FindAnne);

        Assert.That(step, Is.EqualTo(TradeRequestStep.None));
    }

    [Test]
    public void A_walk_to_a_player_asks_to_trade_when_the_player_comes_within_8_meters()
    {
        WalkToAnne();

        var step = _request.Update(new Vector2(100f, 108f), true, FindAnne);

        Assert.That(step.Request, Is.EqualTo(new RequestTradeCommand(TradeKind.Character, AnneId)));
    }

    [Test]
    public void A_walk_to_a_player_asks_to_trade_only_once()
    {
        WalkToAnne();
        _request.Update(new Vector2(100f, 108f), true, FindAnne);

        var step = _request.Update(new Vector2(100f, 107f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void A_walk_measures_the_range_to_the_new_position_of_a_player_that_moves()
    {
        WalkToAnne();

        var step = _request.Update(new Vector2(100f, 108f), true, _ => new Vector2(100f, 90f));

        Assert.That(step, Is.EqualTo(TradeRequestStep.None));
    }

    [Test]
    public void A_walk_that_stops_further_than_8_meters_ends_with_no_request()
    {
        WalkToAnne();
        _request.Update(new Vector2(100f, 112f), false, FindAnne);

        var step = _request.Update(new Vector2(100f, 108f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void A_walk_to_a_player_that_left_the_sight_ends_with_no_request()
    {
        WalkToAnne();
        _request.Update(new Vector2(100f, 112f), true, _ => null);

        var step = _request.Update(new Vector2(100f, 108f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void Cancel_during_the_walk_cancels_the_trade_request()
    {
        WalkToAnne();
        _request.Cancel();

        var step = _request.Update(new Vector2(100f, 108f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    private static Vector2? FindAnne(uint worldId)
    {
        return worldId == AnneId ? AnnePosition : null;
    }

    private void WalkToAnne()
    {
        _request.Start(AnneId, new Vector2(100f, 120f), AnnePosition);
    }
}
