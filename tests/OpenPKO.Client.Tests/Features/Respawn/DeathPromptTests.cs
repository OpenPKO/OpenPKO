using NUnit.Framework;
using OpenPKO.Client.Features.Respawn;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Tests.Features.Respawn;

public class DeathPromptTests
{
    private const string FieldMap = "garner";

    private DeathPrompt _prompt;

    [SetUp]
    public void CreatePrompt()
    {
        _prompt = new DeathPrompt();
    }

    [Test]
    public void A_new_prompt_shows_nothing()
    {
        Assert.That(_prompt.IsWindowOpen, Is.False);
        Assert.That(_prompt.Offer, Is.Null);
    }

    [Test]
    public void A_death_on_a_field_map_opens_the_window()
    {
        _prompt.Die(FieldMap, isOnShip: false);

        Assert.That(_prompt.IsWindowOpen, Is.True);
        Assert.That(_prompt.IsOnShip, Is.False);
    }

    [TestCase("teampk")]
    [TestCase("starena1")]
    [TestCase("starena2")]
    [TestCase("StArena3")]
    public void A_death_on_an_arena_map_opens_no_window(string mapName)
    {
        _prompt.Die(mapName, isOnShip: false);

        Assert.That(_prompt.IsWindowOpen, Is.False);
    }

    [Test]
    public void A_death_on_a_ship_opens_the_window_also_on_an_arena_map()
    {
        _prompt.Die("teampk", isOnShip: true);

        Assert.That(_prompt.IsWindowOpen, Is.True);
        Assert.That(_prompt.IsOnShip, Is.True);
    }

    [Test]
    public void Return_to_town_sends_the_town_respawn_once_and_keeps_the_window_open_while_it_waits()
    {
        _prompt.Die(FieldMap, isOnShip: false);

        var first = _prompt.ReturnToTown();
        var second = _prompt.ReturnToTown();

        Assert.That(first?.Choice, Is.EqualTo(RespawnChoice.Town));
        Assert.That(second, Is.Null);
        Assert.That(_prompt.IsWindowOpen, Is.True);
        Assert.That(_prompt.IsTownRespawnSent, Is.True);
    }

    [Test]
    public void Return_to_town_with_no_open_window_sends_nothing()
    {
        Assert.That(_prompt.ReturnToTown(), Is.Null);
    }

    [Test]
    public void Return_to_town_closes_an_open_revive_offer()
    {
        _prompt.Die(FieldMap, isOnShip: false);
        _prompt.ReceiveOffer("Accept?", RespawnChoice.InPlace);

        _prompt.ReturnToTown();

        Assert.That(_prompt.Offer, Is.Null);
    }

    [TestCase(RespawnChoice.InPlace, RespawnChoice.InPlace)]
    [TestCase(RespawnChoice.MapTown, RespawnChoice.MapTown)]
    public void An_accepted_offer_sends_the_offered_respawn_and_closes_the_window(RespawnChoice offered,
        RespawnChoice expected)
    {
        _prompt.Die(FieldMap, isOnShip: false);
        _prompt.ReceiveOffer("Accept?", offered);

        var command = _prompt.AnswerOffer(isAccepted: true);

        Assert.That(command?.Choice, Is.EqualTo(expected));
        Assert.That(_prompt.Offer, Is.Null);
        Assert.That(_prompt.IsWindowOpen, Is.False);
    }

    [TestCase(RespawnChoice.InPlace, RespawnChoice.InPlaceDeclined)]
    [TestCase(RespawnChoice.MapTown, RespawnChoice.MapTownDeclined)]
    public void A_declined_offer_sends_the_refusal_and_keeps_the_window_open(RespawnChoice offered,
        RespawnChoice expected)
    {
        _prompt.Die(FieldMap, isOnShip: false);
        _prompt.ReceiveOffer("Accept?", offered);

        var command = _prompt.AnswerOffer(isAccepted: false);

        Assert.That(command?.Choice, Is.EqualTo(expected));
        Assert.That(_prompt.Offer, Is.Null);
        Assert.That(_prompt.IsWindowOpen, Is.True);
    }

    [Test]
    public void An_answer_with_no_offer_sends_nothing()
    {
        _prompt.Die(FieldMap, isOnShip: false);

        Assert.That(_prompt.AnswerOffer(isAccepted: true), Is.Null);
        Assert.That(_prompt.IsWindowOpen, Is.True);
    }

    [Test]
    public void A_respawn_closes_the_window_and_the_offer_and_lets_the_next_death_send_again()
    {
        _prompt.Die(FieldMap, isOnShip: false);
        _prompt.ReturnToTown();
        _prompt.ReceiveOffer("Accept?", RespawnChoice.InPlace);

        _prompt.Respawn();

        Assert.That(_prompt.IsWindowOpen, Is.False);
        Assert.That(_prompt.Offer, Is.Null);
        Assert.That(_prompt.IsTownRespawnSent, Is.False);

        _prompt.Die(FieldMap, isOnShip: false);

        Assert.That(_prompt.ReturnToTown()?.Choice, Is.EqualTo(RespawnChoice.Town));
    }
}
