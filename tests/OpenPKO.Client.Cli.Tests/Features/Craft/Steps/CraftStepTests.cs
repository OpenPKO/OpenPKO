using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Craft.Steps;

public class CraftStepTests : ScenarioTest
{
    private const uint GeneratorId = 2952796583;

    private const uint MatchstickId = 2952796584;

    private const uint FurnaceId = 2952796585;

    private const uint AnalyzationToolId = 2952796586;

    [Test]
    public void Craft_talks_to_the_npc_runs_the_craft_and_unlocks_after_the_result()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"));
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 10, productBagSlot: 27, resultText: "11");

        var exitCode = Run("play GM6",
            "craft manufacturing \"Substance Generator\" 15,22,16,17,25,26 0.1 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<OpenNpcDialogCommand>().Single().NpcId, Is.EqualTo(GeneratorId));
        var start = Connection.Sent.OfType<StartCraftCommand>().Single();
        Assert.That(start.Skill, Is.EqualTo(CraftSkill.Manufacturing));
        Assert.That(start.NpcId, Is.EqualTo(GeneratorId));
        Assert.That(start.BagSlots, Is.EqualTo(new int?[] { 15, 22, 16, 17, 25, 26 }));
        var finish = Connection.Sent.OfType<FinishCraftCommand>().Single();
        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Manufacturing));
        Assert.That(finish.NpcId, Is.EqualTo(GeneratorId));
        Assert.That(finish.BagSlots, Is.EqualTo(start.BagSlots));
        Assert.That(finish.Answer, Is.Null);
        Assert.That(Connection.Sent[^1], Is.InstanceOf<UnlockCraftCommand>());
        Assert.That(Output.ToString(), Does.Contain(
            "line 2: craft manufacturing \"Substance Generator\" 15,22,16,17,25,26 0.1 1: done, " +
            "product in bag slot 27, text \"11\" after a run of 10 s"));
    }

    [Test]
    public void Craft_talks_to_the_npc_with_the_world_id_that_the_script_gives()
    {
        EnterWith();
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 10, productBagSlot: 27, resultText: "11");

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<OpenNpcDialogCommand>().Single().NpcId, Is.EqualTo(GeneratorId));
        Assert.That(Connection.Sent.OfType<StartCraftCommand>().Single().NpcId, Is.EqualTo(GeneratorId));
    }

    [Test]
    public void Craft_fails_when_no_npc_of_that_name_is_in_sight()
    {
        EnterWith(Appear(51, "Crab"));

        var exitCode = Run("play GM6", "craft manufacturing Matchstick 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no NPC Matchstick is in sight"));
        Assert.That(Connection.Sent.OfType<OpenNpcDialogCommand>(), Is.Empty);
    }

    [Test]
    public void Craft_stops_after_the_seconds_that_the_script_gives()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"));
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 10, productBagSlot: 27, resultText: "11");
        var stopwatch = new Stopwatch();
        Connection.ReplyTo<StartCraftCommand>(_ =>
        {
            stopwatch.Start();
            return [new CraftRunStartedEvent(CraftSkill.Manufacturing, TimeSpan.FromSeconds(10), string.Empty)];
        });
        Connection.ReplyTo<FinishCraftCommand>(_ =>
        {
            stopwatch.Stop();
            return [new CraftFinishedEvent(CraftSkill.Manufacturing, 27, "11")];
        });

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0.3 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(stopwatch.Elapsed, Is.InRange(TimeSpan.FromSeconds(0.3), TimeSpan.FromSeconds(5)));
    }

    [Test]
    public void Craft_fails_with_the_server_notice_at_a_run_time_of_zero_and_unlocks()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"));
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 10, productBagSlot: 27, resultText: "11");
        Connection.ReplyTo<StartCraftCommand>(_ =>
        [
            new SystemMessageReceivedEvent("Fairy skill level do not match tool level"),
            new CraftRunRejectedEvent(CraftSkill.Manufacturing),
        ]);

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain(
            "failed, the server rejected the run (Fairy skill level do not match tool level)"));
        Assert.That(Connection.Sent.OfType<FinishCraftCommand>(), Is.Empty);
        Assert.That(Connection.Sent[^1], Is.InstanceOf<UnlockCraftCommand>());
    }

    [Test]
    public void Craft_fails_with_the_result_text_and_the_server_notice_at_a_result_with_no_product_and_unlocks()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"));
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 10, productBagSlot: null, resultText: "1");
        Connection.ReplyTo<FinishCraftCommand>(_ =>
        [
            new SystemMessageReceivedEvent("Manufacturing failed"),
            new CraftFinishedEvent(CraftSkill.Manufacturing, null, "1"),
        ]);

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain(
            "failed, no product, text \"1\" after a run of 10 s (Manufacturing failed)"));
        Assert.That(Connection.Sent[^1], Is.InstanceOf<UnlockCraftCommand>());
    }

    [TestCase("0.5", 2, 25)]
    [TestCase("0.255", 1, 25)]
    [TestCase("5", 0.2, 100)]
    public void Craft_of_cooking_stops_with_the_percent_of_the_run_time_up_to_100_at_its_end(string stopSeconds,
        double runSeconds, int percent)
    {
        EnterWith(AppearNpc(MatchstickId, "Matchstick"));
        ReplyToCraft(CraftSkill.Cooking, runSeconds, productBagSlot: 30, resultText: "75");

        var exitCode = Run("play GM6", $"craft cooking Matchstick 15,18,16,17,25,26 {stopSeconds} 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<StartCraftCommand>().Single().Skill, Is.EqualTo(CraftSkill.Cooking));
        var finish = Connection.Sent.OfType<FinishCraftCommand>().Single();
        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Cooking));
        Assert.That(finish.Answer, Is.EqualTo(percent));
    }

    [TestCase("big", 1)]
    [TestCase("small", 0)]
    public void Craft_of_crafting_bets_at_once_after_the_run_time_and_shows_the_dice(string bet, int answer)
    {
        EnterWith(AppearNpc(FurnaceId, "Big Furnace"));
        ReplyToCraft(CraftSkill.Crafting, runSeconds: 30, productBagSlot: 31, resultText: "6,5,4");

        var exitCode = Run("play GM6", $"craft crafting \"Big Furnace\" 15,20,16,17,25,26 {bet} 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<StartCraftCommand>().Single().Skill, Is.EqualTo(CraftSkill.Crafting));
        var finish = Connection.Sent.OfType<FinishCraftCommand>().Single();
        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Crafting));
        Assert.That(finish.Answer, Is.EqualTo(answer));
        Assert.That(Output.ToString(), Does.Contain("done, product in bag slot 31, text \"6,5,4\" after a run of 30 s"));
    }

    [Test]
    public void Craft_of_analyze_sends_four_slots_and_shows_the_target_and_the_server_number()
    {
        EnterWith(AppearNpc(AnalyzationToolId, "Substance Analyzation Tool"));
        ReplyToCraft(CraftSkill.Analyze, runSeconds: 10, productBagSlot: 1, resultText: "61234", runText: "54321");

        var exitCode = Run("play GM6", "craft analyze \"Substance Analyzation Tool\" 15,16,40,41 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<StartCraftCommand>().Single().BagSlots,
            Is.EqualTo(new int?[] { 15, 16, 40, 41 }));
        var finish = Connection.Sent.OfType<FinishCraftCommand>().Single();
        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Analyze));
        Assert.That(finish.Answer, Is.Null);
        Assert.That(Output.ToString(),
            Does.Contain("done, result 1, text \"61234\" after a run of 10 s with the run text \"54321\""));
    }

    [Test]
    public void Craft_fails_and_unlocks_when_the_npc_opens_the_window_of_another_craft_skill()
    {
        EnterWith(AppearNpc(MatchstickId, "Matchstick"));
        ReplyToCraft(CraftSkill.Cooking, runSeconds: 10, productBagSlot: 30, resultText: "75");

        var exitCode = Run("play GM6", "craft manufacturing Matchstick 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, the NPC opened the Cooking craft window"));
        Assert.That(Connection.Sent.OfType<StartCraftCommand>(), Is.Empty);
        Assert.That(Connection.Sent[^1], Is.InstanceOf<UnlockCraftCommand>());
    }

    [Test]
    public void Craft_fails_with_no_unlock_when_no_craft_window_opens()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"));

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 0.2");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no craft window in 0.2 s"));
        Assert.That(Connection.Sent.OfType<UnlockCraftCommand>(), Is.Empty);
    }

    [Test]
    public void Craft_does_not_count_craft_events_from_before_the_step()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"), new CraftWindowOpenedEvent(CraftSkill.Manufacturing),
            new CraftRunStartedEvent(CraftSkill.Manufacturing, TimeSpan.FromSeconds(10), string.Empty),
            new CraftFinishedEvent(CraftSkill.Manufacturing, 27, "11"));

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 0.2");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no craft window in 0.2 s"));
        Assert.That(Connection.Sent.OfType<StartCraftCommand>(), Is.Empty);
    }

    [Test]
    public void Craft_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run($"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent, Is.Empty);
    }

    [Test]
    public void Craft_fails_at_a_run_time_of_zero_with_no_server_notice()
    {
        EnterWith(AppearNpc(GeneratorId, "Substance Generator"));
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 0, productBagSlot: 27, resultText: "11");
        Connection.ReplyTo<StartCraftCommand>(_ => [new CraftRunRejectedEvent(CraftSkill.Manufacturing)]);

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} 15,22,16,17,25,26 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, the server rejected the run"));
        Assert.That(Output.ToString(), Does.Not.Contain("()"));
    }

    [Test]
    public void Craft_sends_an_empty_slot_for_a_dash()
    {
        EnterWith();
        ReplyToCraft(CraftSkill.Manufacturing, runSeconds: 10, productBagSlot: 27, resultText: "11");

        var exitCode = Run("play GM6", $"craft manufacturing {GeneratorId} -,22,16,17,-,- 0 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<StartCraftCommand>().Single().BagSlots,
            Is.EqualTo(new int?[] { null, 22, 16, 17, null, null }));
    }

    [TestCase("forging 1 15,22,16,17,25,26 0", "'forging' is not a craft skill: manufacturing, analyze, crafting or cooking")]
    [TestCase("1 1 15,22,16,17,25,26 0", "'1' is not a craft skill: manufacturing, analyze, crafting or cooking")]
    [TestCase("manufacturing 1 15,22,16 0", "manufacturing takes 6 bag slots, got 3")]
    [TestCase("analyze 1 15,22,16,17,25,26 0", "analyze takes 4 bag slots, got 6")]
    [TestCase("cooking 1 15,22,x,17,25,26 0", "'x' is not a bag slot from 0 to 32767 or - for an empty slot")]
    [TestCase("cooking 1 15,22,,17,25,26 0", "'' is not a bag slot from 0 to 32767 or - for an empty slot")]
    [TestCase("manufacturing 1 15,22,16,17,25,26 big", "'big' is not a number of seconds")]
    [TestCase("crafting 1 15,22,16,17,25,26 2", "'2' is not a bet: big or small")]
    public void Craft_with_bad_arguments_fails_at_its_line(string arguments, string reason)
    {
        var exitCode = Run($"craft {arguments}");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain($"line 1: craft {arguments}: failed, {reason}"));
    }

    private void EnterWith(params IServerEvent[] events)
    {
        ReplyToLogIn("GM6");
        Connection.ReplyTo<BeginPlayCommand>(_ => [CreateEnteredMap("GM6", new Vector2(877f, 3645f)), .. events]);
    }

    private void ReplyToCraft(CraftSkill skill, double runSeconds, int? productBagSlot, string resultText,
        string runText = "")
    {
        Connection.ReplyTo<OpenNpcDialogCommand>(_ => [new CraftWindowOpenedEvent(skill)]);
        Connection.ReplyTo<StartCraftCommand>(_ =>
            [new CraftRunStartedEvent(skill, TimeSpan.FromSeconds(runSeconds), runText)]);
        Connection.ReplyTo<FinishCraftCommand>(_ => [new CraftFinishedEvent(skill, productBagSlot, resultText)]);
    }

    private static CharacterAppearedEvent AppearNpc(uint worldId, string name)
    {
        var appeared = Appear(worldId, name);

        return new CharacterAppearedEvent(appeared.Character with { ControlType = CharacterControlType.Npc },
            appeared.SeeType, appeared.SceneEvent);
    }
}
