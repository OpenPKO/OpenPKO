using System;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Skills.Steps;

public class WaitStateStepTests : ScenarioTest
{
    private const int Stealth = 43;

    private const int EnergyShield = 83;

    private const uint OtherId = 51;

    [Test]
    public void Wait_state_on_ends_at_a_state_sync_of_the_own_character_that_has_the_state()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        {
            Connection.Queue(StateSync(PlayerId, Stealth), afterDrains: 5);

            return
            [
                CreateEnteredMap("Observer", Vector2.Zero), StateSync(OtherId, Stealth),
                StateSync(PlayerId, EnergyShield),
            ];
        });

        var exitCode = Run("play Observer", "wait-state 43 on 5");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(), Does.Contain(
            "line 2: wait-state 43 on 5: done, state 43 is on, SkillStatesChangedEvent { WorldId = 40, States = [{ Id = 43, Level = 1, TimeLeft = 00:00:30, Duration = 00:00:30 }] } arrived"));
    }

    [Test]
    public void Wait_state_on_ends_at_the_state_block_of_a_hit_on_the_own_character()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), Hit(OtherId, Stealth), Hit(PlayerId, Stealth)]);

        var exitCode = Run("play Observer", "wait-state 43 on 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(), Does.Contain("done, state 43 is on, CharacterHitEvent { WorldId = 40"));
    }

    [Test]
    public void Wait_state_off_ends_at_a_state_sync_of_the_own_character_with_no_state()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), StateSync(PlayerId, Stealth), StateSync(PlayerId)]);

        var exitCode = Run("play Observer", "wait-state 43 off 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(),
            Does.Contain("done, state 43 is off, SkillStatesChangedEvent { WorldId = 40, States = [] }"));
    }

    [Test]
    public void Wait_state_on_ends_at_the_state_list_of_a_map_enter_of_the_own_character()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        {
            Connection.Queue(EnterWithStates(Stealth), afterDrains: 5);

            return [CreateEnteredMap("Observer", Vector2.Zero)];
        });

        var exitCode = Run("play Observer", "wait-state 43 on 5");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(), Does.Contain("done, state 43 is on, MapEnteredEvent"));
    }

    [Test]
    public void Wait_state_off_ends_at_the_state_list_of_a_character_see_of_the_own_character()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), StateSync(PlayerId, Stealth),
            new CharacterAppearedEvent(CreateEnteredMap("Observer", Vector2.Zero).Character, SeeType.New, null),
        ]);

        var exitCode = Run("play Observer", "wait-state 43 off 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(), Does.Contain("done, state 43 is off, CharacterAppearedEvent"));
    }

    [Test]
    public void Wait_state_off_fails_at_its_time_limit_when_only_a_cast_block_has_no_state()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), Cast(EnergyShield), StateSync(PlayerId, Stealth)]);

        var exitCode = Run("play Observer", "wait-state 43 off 0.2");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain(
            "line 2: wait-state 43 off 0.2: failed, no state list of Observer without state 43 in 0.2 s"));
    }

    [TestCase("wait-state 43 maybe", "'maybe' is not on or off")]
    [TestCase("wait-state 300 on", "'300' is not a state id from 0 to 255")]
    public void Wait_state_refuses_a_bad_argument(string line, string reason)
    {
        var exitCode = Run(line);

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain(reason));
    }

    private static SkillStatesChangedEvent StateSync(uint worldId, params int[] stateIds)
    {
        return new SkillStatesChangedEvent(worldId,
            Array.ConvertAll(stateIds,
                id => new CharacterSkillState(id, 1, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30))));
    }

    private static MapEnteredEvent EnterWithStates(params int[] stateIds)
    {
        var entered = CreateEnteredMap("Observer", Vector2.Zero);

        return new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character, entered.Bag,
            entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
            SkillStates = Array.ConvertAll(stateIds, id => new CharacterSkillState(id, 1)),
        };
    }

    private static CharacterHitEvent Hit(uint worldId, int stateId)
    {
        return new CharacterHitEvent(worldId, OtherId, 123,
            new HitResult(false, new ChangedAttributes(), [new CharacterSkillState(stateId, 1)]), null,
            isCritical: false, isMissed: false, null);
    }

    private static CharacterCastEvent Cast(int stateId)
    {
        return new CharacterCastEvent(PlayerId, 1, 123, TimeSpan.FromSeconds(1), null, null, FightStates.None,
            new ChangedAttributes(), [new CharacterSkillState(stateId, 1)]);
    }
}
