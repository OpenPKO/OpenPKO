using System;
using System.Collections.Generic;
using System.Globalization;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.NpcDialog.Commands;

namespace OpenPKO.Client.Cli.Features.Craft.Steps;

public class CraftStep(CraftSkill skill, string npcIdOrName, IReadOnlyList<int?> bagSlots, TimeSpan stopAfter,
    int? bet, TimeSpan timeLimit) : IParsableStep<CraftStep>
{
    private static readonly Dictionary<string, CraftSkill> SkillsByName = new()
    {
        ["manufacturing"] = CraftSkill.Manufacturing,
        ["analyze"] = CraftSkill.Analyze,
        ["crafting"] = CraftSkill.Crafting,
        ["cooking"] = CraftSkill.Cooking,
    };

    public static string Usage => "craft <skill> <npc id | name> <bag slots> <stop seconds | big | small> [timeout]";

    public static string Description =>
        "talk to the craft NPC, start the craft with the bag slots, answer the game and wait for the result";

    public static CraftStep Parse(StepArguments arguments)
    {
        var skillText = arguments.ReadText(0);

        if (!SkillsByName.TryGetValue(skillText, out var skill))
        {
            throw new StepFailedException(
                $"'{skillText}' is not a craft skill: manufacturing, analyze, crafting or cooking");
        }

        var bagSlots = arguments.ReadBagSlotList(2);
        var slotCount = CraftRequestLayout.Of(skill).SlotCount;

        if (bagSlots.Count != slotCount)
        {
            throw new StepFailedException($"{skillText} takes {slotCount} bag slots, got {bagSlots.Count}");
        }

        return CraftRequestLayout.Of(skill).AnswerKind == CraftAnswerKind.Bet
            ? new CraftStep(skill, arguments.ReadText(1), bagSlots, TimeSpan.Zero, ReadBet(arguments.ReadText(3)),
                arguments.ReadTimeLimit(4))
            : new CraftStep(skill, arguments.ReadText(1), bagSlots, arguments.ReadSeconds(3), null,
                arguments.ReadTimeLimit(4));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        var npcId = FindNpcId(session);
        var notices = new List<string>();

        void KeepNotice(IServerEvent serverEvent)
        {
            if (serverEvent is SystemMessageReceivedEvent notice)
            {
                notices.Add(notice.Text);
            }
        }

        session.Events.RemoveAll(IsCraftEvent);
        session.EventArrived += KeepNotice;

        try
        {
            var opened = OpenWindow(session, npcId);

            try
            {
                return opened.Skill == skill
                    ? RunCraft(session, npcId, notices)
                    : throw new StepFailedException($"the NPC opened the {opened.Skill} craft window");
            }
            finally
            {
                if (session.IsOpen)
                {
                    session.Send(new UnlockCraftCommand());
                }
            }
        }
        finally
        {
            session.EventArrived -= KeepNotice;
        }
    }

    private CraftWindowOpenedEvent OpenWindow(ScenarioSession session, uint npcId)
    {
        CraftWindowOpenedEvent? opened = null;

        session.Send(new OpenNpcDialogCommand(npcId));
        session.WaitUntil(timeLimit, "craft window",
            () => (opened = session.Events.Take(serverEvent => serverEvent is CraftWindowOpenedEvent)
                as CraftWindowOpenedEvent) != null);

        return opened!;
    }

    private StepResult RunCraft(ScenarioSession session, uint npcId, IReadOnlyList<string> notices)
    {
        session.Send(new StartCraftCommand(skill, npcId, bagSlots));

        var run = session.WaitForReply<CraftRunStartedEvent, CraftRunRejectedEvent>(timeLimit, "craft run time",
            _ => "the server rejected the run" + DescribeNotices(notices));
        var stopTime = stopAfter < run.RunTime ? stopAfter : run.RunTime;

        session.DrainFor(stopTime, "the craft run");
        session.Send(new FinishCraftCommand(skill, npcId, bagSlots, FindAnswer(stopTime, run.RunTime)));

        CraftFinishedEvent? finished = null;

        session.WaitUntil(timeLimit, "craft result",
            () => (finished = session.Events.Take(serverEvent => serverEvent is CraftFinishedEvent)
                as CraftFinishedEvent) != null);

        var result = $"text \"{finished!.Text}\" after a run of {ValueText.FromSeconds(run.RunTime)}" +
                     (run.Text.Length > 0 ? $" with the run text \"{run.Text}\"" : string.Empty) +
                     DescribeNotices(notices);

        return finished.ProductBagSlot switch
        {
            { } analyzeResult when skill == CraftSkill.Analyze => StepResult.Done($"result {analyzeResult}, {result}"),
            { } productBagSlot => StepResult.Done($"product in bag slot {productBagSlot}, {result}"),
            null => throw new StepFailedException($"no product, {result}"),
        };
    }

    private int? FindAnswer(TimeSpan stopTime, TimeSpan runTime)
    {
        return CraftRequestLayout.Of(skill).AnswerKind switch
        {
            CraftAnswerKind.Bet => bet,
            CraftAnswerKind.Percent => (int)(stopTime.Ticks * CraftRequestLayout.FullPercent / runTime.Ticks),
            _ => null,
        };
    }

    private uint FindNpcId(ScenarioSession session)
    {
        if (uint.TryParse(npcIdOrName, NumberStyles.None, CultureInfo.InvariantCulture, out var worldId))
        {
            return worldId;
        }

        var position = session.GetState<PlayState>().Position;

        return session.GetState<SightState>().FindNearestLiving(npcIdOrName, position)?.WorldId ??
               throw new StepFailedException($"no NPC {npcIdOrName} is in sight");
    }

    private static int ReadBet(string text)
    {
        return text switch
        {
            "big" => CraftRequestLayout.BigBet,
            "small" => CraftRequestLayout.SmallBet,
            _ => throw new StepFailedException($"'{text}' is not a bet: big or small"),
        };
    }

    private static string DescribeNotices(IReadOnlyList<string> notices)
    {
        return notices.Count > 0 ? $" ({string.Join("; ", notices)})" : string.Empty;
    }

    private static bool IsCraftEvent(IServerEvent serverEvent)
    {
        return serverEvent is CraftWindowOpenedEvent or CraftRunStartedEvent or CraftRunRejectedEvent
            or CraftFinishedEvent;
    }
}
