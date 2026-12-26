using NUnit.Framework;
using OpenPKO.Client.Features.Trade;

namespace OpenPKO.Client.Tests.Features.Trade;

public class TradeRequestBlockTests
{
    [Test]
    public void Two_characters_on_land_of_level_six_or_more_can_trade_out_of_the_arena()
    {
        Assert.That(TradeRequest.FindBlock(false, false, 6, "garner"), Is.EqualTo(TradeRequestBlock.None));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void A_character_on_a_ship_cannot_trade(bool isOnShip, bool isTargetOnShip)
    {
        Assert.That(TradeRequest.FindBlock(isOnShip, isTargetOnShip, 40, "garner"),
            Is.EqualTo(TradeRequestBlock.NotOnLand));
    }

    [Test]
    public void A_character_below_level_six_cannot_ask_for_a_trade()
    {
        Assert.That(TradeRequest.FindBlock(false, false, 5, "garner"), Is.EqualTo(TradeRequestBlock.LowLevel));
    }

    [TestCase("starena1")]
    [TestCase("starena2")]
    [TestCase("StArena3")]
    public void No_trade_on_an_arena_map(string mapName)
    {
        Assert.That(TradeRequest.FindBlock(false, false, 40, mapName), Is.EqualTo(TradeRequestBlock.ArenaMap));
    }
}
