using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Top.Client.Messages;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;

namespace Top.Client.Cli.Tests.Features.Combat.Steps;

public class GatherStepTests : ScenarioTest
{
    private const uint FirId = 51;

    private const int FirHandle = 67108867;

    private const int WoodcuttingSkillId = 200;

    private static readonly Vector2 FirPosition = new(2104f, 2783f);

    [Test]
    public void Gather_casts_woodcutting_on_the_tree_and_ends_at_its_death_with_its_health()
    {
        EnterWith(AppearResource(FirId, "Fir", CharacterControlType.MonsterTree));
        Connection.ReplyTo<CastSkillCommand>(_ =>
        [
            Cast(FightStates.None), Hit(health: 9), Cast(FightStates.None), Hit(health: 0, isDead: true),
            Cast(FightStates.TargetDead),
        ]);

        var exitCode = Run("play Observer", "gather Fir 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillCommand>().Single();
        Assert.That(cast.SkillId, Is.EqualTo(WoodcuttingSkillId));
        Assert.That(cast.TargetId, Is.EqualTo(FirId));
        Assert.That(cast.TargetHandle, Is.EqualTo(FirHandle));
        Assert.That(cast.Path, Is.EqualTo(new[] { new Vector2(2100f, 2780f), FirPosition }));
        Assert.That(Output.ToString(), Does.Contain("line 2: gather Fir 1: done, Fir died, health 0 after 2 hits"));
    }

    [TestCase(CharacterControlType.MonsterMine, 201)]
    [TestCase(CharacterControlType.MonsterFish, 231)]
    [TestCase(CharacterControlType.MonsterDeadShip, 232)]
    public void Gather_takes_the_skill_of_the_resource_kind(CharacterControlType controlType, int skillId)
    {
        EnterWith(AppearResource(FirId, "Ore", controlType));
        Connection.ReplyTo<CastSkillCommand>(_ => [Hit(health: 0, isDead: true)]);

        var exitCode = Run("play Observer", "gather Ore 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<CastSkillCommand>().Single().SkillId, Is.EqualTo(skillId));
    }

    [Test]
    public void Gather_stops_the_server_at_a_hit_with_no_health_change()
    {
        EnterWith(AppearResource(FirId, "Fir", CharacterControlType.MonsterTree));
        Connection.ReplyTo<CastSkillCommand>(_ => [Cast(FightStates.None), Hit(health: null)]);

        var exitCode = Run("play Observer", "gather Fir 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<StopMoveCommand>(), Has.Exactly(1).Items);
        Assert.That(Output.ToString(),
            Does.Contain("line 2: gather Fir 1: done, a hit did not change the health, health 10 after 1 hits"));
    }

    [Test]
    public void Gather_stops_at_a_failed_action()
    {
        EnterWith(AppearResource(FirId, "Fir", CharacterControlType.MonsterTree));
        Connection.ReplyTo<CastSkillCommand>(_ =>
            [new ActionFailedEvent(PlayerId, 2, ActionFailureReason.AlreadyActing)]);

        var exitCode = Run("play Observer", "gather Fir 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(),
            Does.Contain("line 2: gather Fir 1: done, the server refused the cast (AlreadyActing), health 10 after 0 hits"));
    }

    [Test]
    public void Gather_stops_at_a_skill_source_with_a_fail_flag()
    {
        EnterWith(AppearResource(FirId, "Fir", CharacterControlType.MonsterTree));
        Connection.ReplyTo<CastSkillCommand>(_ => [Cast(FightStates.None), Hit(health: 9), Cast(FightStates.NoExpend)]);

        var exitCode = Run("play Observer", "gather Fir 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(),
            Does.Contain("line 2: gather Fir 1: done, the fight stopped (NoExpend), health 9 after 1 hits"));
    }

    [Test]
    public void Gather_fails_on_an_actor_that_is_not_a_resource()
    {
        EnterWith(Appear(FirId, "Crab"));

        var exitCode = Run("play Observer", "gather Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: gather Crab 1: failed, no living resource Crab is in sight"));
        Assert.That(Connection.Sent.OfType<CastSkillCommand>(), Is.Empty);
    }

    private void EnterWith(params IServerEvent[] events)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", new Vector2(2100f, 2780f)), .. events]);
    }

    private static CharacterAppearedEvent AppearResource(uint worldId, string name, CharacterControlType controlType)
    {
        var appeared = Appear(worldId, name);

        return new CharacterAppearedEvent(appeared.Character with
        {
            ControlType = controlType, Position = FirPosition, Handle = FirHandle, Health = 10, MaxHealth = 10,
        }, appeared.SeeType, appeared.SceneEvent);
    }

    private static CharacterCastEvent Cast(FightStates fightState)
    {
        return new CharacterCastEvent(PlayerId, 1, WoodcuttingSkillId, TimeSpan.FromSeconds(1.5), FirId, FirPosition,
            fightState, new ChangedAttributes(), []);
    }

    private static CharacterHitEvent Hit(int? health, bool isDead = false)
    {
        return new CharacterHitEvent(FirId, PlayerId, WoodcuttingSkillId,
            new HitResult(isDead, new ChangedAttributes { Health = health }), null, isCritical: false, isMissed: false,
            null);
    }
}
