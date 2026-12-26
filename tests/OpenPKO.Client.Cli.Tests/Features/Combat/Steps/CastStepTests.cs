using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Combat.Steps;

public class CastStepTests : ScenarioTest
{
    private const uint CrabId = 51;

    private const int CrabHandle = 67108867;

    private const int PlayerHandle = 16777223;

    private static readonly Vector2 PlayerPosition = new(2100f, 2780f);

    private static readonly Vector2 CrabPosition = new(2104f, 2783f);

    [Test]
    public void Cast_on_a_monster_sends_the_skill_with_its_ids_and_waits_for_the_skill_source()
    {
        EnterWith(AppearCrab());
        Connection.ReplyTo<CastSkillCommand>(command => [Cast(command.SkillId, FightStates.None)]);

        var exitCode = Run("play Observer", "cast 35 Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillCommand>().Single();
        Assert.That(cast.WorldId, Is.EqualTo(PlayerId));
        Assert.That(cast.Path, Is.EqualTo(new[] { PlayerPosition, CrabPosition }));
        Assert.That(cast.SkillId, Is.EqualTo(35));
        Assert.That(cast.TargetId, Is.EqualTo(CrabId));
        Assert.That(cast.TargetHandle, Is.EqualTo(CrabHandle));
        Assert.That(Output.ToString(), Does.Contain("line 2: cast 35 Crab 1: done, skill 35 cast, fight state None"));
    }

    [Test]
    public void Cast_on_a_resource_sends_the_skill_with_the_ids_of_the_resource()
    {
        var appeared = Appear(CrabId, "Fir");
        EnterWith(new CharacterAppearedEvent(appeared.Character with
        {
            ControlType = CharacterControlType.MonsterTree, Position = CrabPosition, Handle = CrabHandle,
        }, appeared.SeeType, appeared.SceneEvent));
        Connection.ReplyTo<CastSkillCommand>(command => [Cast(command.SkillId, FightStates.None)]);

        var exitCode = Run("play Observer", "cast 200 Fir 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillCommand>().Single();
        Assert.That(cast.SkillId, Is.EqualTo(200));
        Assert.That(cast.TargetId, Is.EqualTo(CrabId));
        Assert.That(cast.TargetHandle, Is.EqualTo(CrabHandle));
    }

    [Test]
    public void Cast_on_self_sends_the_caster_ids_and_two_equal_points_at_the_caster()
    {
        EnterWith();
        Connection.ReplyTo<CastSkillCommand>(command => [Cast(command.SkillId, FightStates.Stop)]);

        var exitCode = Run("play Observer", "cast 51 self 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillCommand>().Single();
        Assert.That(cast.Path, Is.EqualTo(new[] { PlayerPosition, PlayerPosition }));
        Assert.That(cast.TargetId, Is.EqualTo(PlayerId));
        Assert.That(cast.TargetHandle, Is.EqualTo(PlayerHandle));
        Assert.That(Output.ToString(), Does.Contain("done, skill 51 cast, fight state Stop"));
    }

    [Test]
    public void Cast_on_a_ground_point_sends_the_point_as_the_path_end_and_the_target()
    {
        EnterWith();
        Connection.ReplyTo<CastSkillOnGroundCommand>(command => [Cast(command.SkillId, FightStates.None)]);

        var exitCode = Run("play Observer", "cast 107 2102.5,2781 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var cast = Connection.Sent.OfType<CastSkillOnGroundCommand>().Single();
        Assert.That(cast.WorldId, Is.EqualTo(PlayerId));
        Assert.That(cast.Path, Is.EqualTo(new[] { PlayerPosition, new Vector2(2102.5f, 2781f) }));
        Assert.That(cast.SkillId, Is.EqualTo(107));
        Assert.That(cast.GroundPoint, Is.EqualTo(new Vector2(2102.5f, 2781f)));
    }

    [Test]
    public void Cast_skips_the_skill_source_of_a_different_skill()
    {
        EnterWith();
        Connection.ReplyTo<CastSkillCommand>(command =>
            [Cast(28, FightStates.Stop), Cast(command.SkillId, FightStates.None)]);

        var exitCode = Run("play Observer", "cast 51 self 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(), Does.Contain("done, skill 51 cast, fight state None"));
    }

    [Test]
    public void Cast_fails_when_the_server_refuses_the_skill()
    {
        EnterWith();
        Connection.ReplyTo<CastSkillCommand>(_ => [new ActionFailedEvent(PlayerId, 2, ActionFailureReason.NoSkill)]);

        var exitCode = Run("play Observer", "cast 51 self 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, the server refused the cast (NoSkill)"));
    }

    [Test]
    public void Cast_fails_when_the_walk_into_attack_range_stops()
    {
        EnterWith(AppearCrab());
        Connection.ReplyTo<CastSkillCommand>(_ =>
            [new CharacterMovedEvent(PlayerId, [CrabPosition], MoveStates.Arrive, 1)]);

        var exitCode = Run("play Observer", "cast 35 Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, the walk into attack range stopped (Arrive)"));
    }

    [Test]
    public void Cast_fails_with_no_living_monster_of_that_name_in_sight()
    {
        EnterWith();

        var exitCode = Run("play Observer", "cast 35 Crab 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no living Crab is in sight"));
        Assert.That(Connection.Sent.OfType<CastSkillCommand>(), Is.Empty);
    }

    [TestCase("cast zero self")]
    [TestCase("cast -1 self")]
    public void Cast_needs_a_skill_id(string line)
    {
        var exitCode = Run(line);

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("is not a skill id"));
    }

    private void EnterWith(params IServerEvent[] events)
    {
        ReplyToLogIn("Observer");
        var entered = CreateEnteredMap("Observer", PlayerPosition);
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character with { Handle = PlayerHandle },
                entered.Bag, entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId)
            {
                SkillBag = entered.SkillBag,
            },
            .. events,
        ]);
    }

    private static CharacterAppearedEvent AppearCrab()
    {
        var appeared = Appear(CrabId, "Crab");

        return new CharacterAppearedEvent(appeared.Character with { Position = CrabPosition, Handle = CrabHandle },
            appeared.SeeType, appeared.SceneEvent);
    }

    private static CharacterCastEvent Cast(int skillId, FightStates fightState)
    {
        return new CharacterCastEvent(PlayerId, 1, skillId, TimeSpan.FromSeconds(1), CrabId, CrabPosition, fightState,
            new ChangedAttributes(), []);
    }
}
