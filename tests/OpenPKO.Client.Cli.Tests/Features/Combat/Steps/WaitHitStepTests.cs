using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Combat.Steps;

public class WaitHitStepTests : ScenarioTest
{
    [Test]
    public void Wait_hit_ends_at_a_hit_on_the_named_actor_also_after_it_left_sight()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        {
            Connection.Queue(Hit(51, hp: 12), afterDrains: 5);
            Connection.Queue(new CharacterDisappearedEvent(51, SeeType.New), afterDrains: 5);

            return [CreateEnteredMap("Observer", Vector2.Zero), Appear(50, "Guard"), Appear(51, "Crab"), Hit(50, 3)];
        });

        var exitCode = Run("play Observer", "wait-hit Crab 5");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(),
            Does.Contain("line 2: wait-hit Crab 5: done, CharacterHitEvent { WorldId = 51, SourceId = 40"));
    }

    [Test]
    public void Wait_hit_ends_at_a_hit_on_the_own_character()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ => [CreateEnteredMap("Observer", Vector2.Zero), Hit(PlayerId, 90)]);

        var exitCode = Run("play Observer", "wait-hit Observer 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
    }

    [Test]
    public void Wait_hit_fails_at_its_time_limit_with_no_hit_on_the_named_actor()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ => [CreateEnteredMap("Observer", Vector2.Zero), Appear(51, "Crab")]);

        var exitCode = Run("play Observer", "wait-hit Crab 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: wait-hit Crab 0.1: failed, no hit on Crab in 0.1 s"));
    }

    private static CharacterHitEvent Hit(uint worldId, int hp)
    {
        return new CharacterHitEvent(worldId, PlayerId, 28,
            new HitResult(false, new ChangedAttributes { Hp = hp }), null, isCritical: false, isMissed: false,
            null);
    }
}
