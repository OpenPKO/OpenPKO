using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Combat.Steps;

public class FightStepTests : ScenarioTest
{
    private const uint AnneId = 52;

    private const int AnneHandle = 67108870;

    [TestCase("duel", FightKind.Duel, "asked Anne to a duel")]
    [TestCase("party", FightKind.PartyFight, "asked Anne to a party fight")]
    public void Fight_sends_the_fight_ask_with_the_ids_of_the_player_in_sight(string word, FightKind kind,
        string result)
    {
        EnterWith(AppearAnne());

        var exitCode = Run("play Observer", $"fight {word} Anne");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<FightAskCommand>().Single(),
            Is.EqualTo(new FightAskCommand(kind, AnneId, AnneHandle)));
        Assert.That(Output.ToString(), Does.Contain($"line 2: fight {word} Anne: done, {result}"));
    }

    [Test]
    public void Fight_fails_when_the_player_is_not_in_sight()
    {
        EnterWith();

        var exitCode = Run("play Observer", "fight duel Anne");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: fight duel Anne: failed, no living Anne is in sight"));
        Assert.That(Connection.Sent.OfType<FightAskCommand>(), Is.Empty);
    }

    [Test]
    public void Fight_refuses_a_kind_that_is_not_duel_or_party()
    {
        var exitCode = Run("fight brawl Anne");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("'brawl' is not duel or party"));
    }

    private void EnterWith(params CharacterAppearedEvent[] events)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", new System.Numerics.Vector2(2100f, 2780f)), .. events]);
    }

    private static CharacterAppearedEvent AppearAnne()
    {
        var appeared = Appear(AnneId, "Anne");

        return new CharacterAppearedEvent(appeared.Character with { Handle = AnneHandle }, appeared.SeeType,
            appeared.SceneEvent);
    }
}
