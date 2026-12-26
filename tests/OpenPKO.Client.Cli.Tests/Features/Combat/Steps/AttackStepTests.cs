using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Combat.Steps;

public class AttackStepTests : ScenarioTest
{
    private const uint CrabId = 51;

    private const int CrabHandle = 67108867;

    private static readonly Vector2 CrabPosition = new(2104f, 2783f);

    [Test]
    public void Attack_casts_the_default_skill_at_the_crab_and_ends_at_its_death()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition));
        Connection.ReplyTo<CastSkillCommand>(_ =>
        [
            new CharacterMovedEvent(PlayerId, [new Vector2(2102f, 2782f)], MoveStates.InRange | MoveStates.Cancel,
                1),
            Cast(FightStates.None),
            Hit(CrabId, isDead: false),
            Hit(CrabId, isDead: true),
            Cast(FightStates.TargetDead),
        ]);

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillCommand>().Single();
        Assert.That(cast.WorldId, Is.EqualTo(PlayerId));
        Assert.That(cast.Path, Is.EqualTo(new[] { new Vector2(2100f, 2780f), CrabPosition }));
        Assert.That(cast.SkillId, Is.EqualTo(28));
        Assert.That(cast.TargetId, Is.EqualTo(CrabId));
        Assert.That(cast.TargetHandle, Is.EqualTo(CrabHandle));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: attack Crab 1: done, Crab died, the attack ended at (2102, 2782)"));
    }

    [Test]
    public void Attack_casts_the_default_skill_of_the_last_skill_bag_sync()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition),
            new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Modify, 25, []));
        Connection.ReplyTo<CastSkillCommand>(_ => [Hit(CrabId, isDead: true)]);

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<CastSkillCommand>().Single().SkillId, Is.EqualTo(25));
    }

    [Test]
    public void Attack_takes_the_nearest_living_crab_at_its_last_position()
    {
        var movedTo = new Vector2(2101f, 2781f);
        EnterWith(AppearCrab(52, new Vector2(2101f, 2780f)), Hit(52, isDead: true),
            AppearCrab(CrabId, new Vector2(2110f, 2790f)), AppearCrab(53, new Vector2(2120f, 2790f)),
            new CharacterMovedEvent(CrabId, [movedTo], MoveStates.Arrive, 1));
        Connection.ReplyTo<CastSkillCommand>(command => [Hit(command.TargetId, isDead: true)]);

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillCommand>().Single();
        Assert.That(cast.TargetId, Is.EqualTo(CrabId));
        Assert.That(cast.Path[^1], Is.EqualTo(movedTo));
    }

    [Test]
    public void Attack_fails_when_the_fight_stops_before_the_death()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition));
        Connection.ReplyTo<CastSkillCommand>(_ => [Hit(CrabId, isDead: false), Cast(FightStates.TargetOut)]);

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: attack Crab 1: failed, the fight stopped (TargetOut)"));
    }

    [Test]
    public void Attack_fails_when_the_server_refuses_the_skill()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition));
        Connection.ReplyTo<CastSkillCommand>(_ =>
            [new ActionFailedEvent(PlayerId, 2, ActionFailureReason.NoSkill)]);

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: attack Crab 1: failed, the server refused the attack (NoSkill)"));
    }

    [Test]
    public void Attack_fails_when_the_walk_arrives_out_of_range()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition));
        Connection.ReplyTo<CastSkillCommand>(_ =>
            [new CharacterMovedEvent(PlayerId, [CrabPosition], MoveStates.Arrive, 1)]);

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: attack Crab 1: failed, the walk into range stopped (Arrive)"));
    }

    [Test]
    public void Attack_fails_with_no_living_actor_of_that_name_in_sight()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition), Hit(CrabId, isDead: true));

        var exitCode = Run("play Observer", "attack Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: attack Crab 1: failed, no living Crab is in sight"));
        Assert.That(Connection.Sent.OfType<CastSkillCommand>(), Is.Empty);
    }

    [Test]
    public void Attack_fails_at_its_time_limit_when_the_actor_does_not_die()
    {
        EnterWith(AppearCrab(CrabId, CrabPosition));
        Connection.ReplyTo<CastSkillCommand>(_ => [Hit(CrabId, isDead: false)]);

        var exitCode = Run("play Observer", "attack Crab 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: attack Crab 0.1: failed, no death of Crab in 0.1 s"));
    }

    private void EnterWith(params IServerEvent[] events)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", new Vector2(2100f, 2780f)), .. events]);
    }

    private static CharacterAppearedEvent AppearCrab(uint worldId, Vector2 position)
    {
        var appeared = Appear(worldId, "Crab");

        return new CharacterAppearedEvent(appeared.Character with { Position = position, Handle = CrabHandle },
            appeared.SeeType, appeared.SceneEvent);
    }

    private static CharacterCastEvent Cast(FightStates fightState)
    {
        return new CharacterCastEvent(PlayerId, 1, 28, TimeSpan.FromSeconds(1), CrabId, CrabPosition, fightState,
            new ChangedAttributes(), []);
    }

    private static CharacterHitEvent Hit(uint worldId, bool isDead)
    {
        return new CharacterHitEvent(worldId, PlayerId, 28, new HitResult(isDead, new ChangedAttributes()), null,
            isCritical: false, isMissed: false, null);
    }
}
