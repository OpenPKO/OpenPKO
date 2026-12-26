using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Quests;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Quests;

[TestSuite]
[RequireGodotRuntime]
public class QuestWindowTests
{
    private const string ScenePath = "res://Features/Quests/QuestWindow.tscn";

    private const int LeavesId = 721;

    private const int StoryId = 300;

    private const int GuildId = 400;

    private static readonly CharacterTable Characters = new([]);

    private static readonly QuestPins NoPins = new(false, []);

    private static readonly QuestTable Quests = new([
        new QuestEntry { Id = LeavesId, Name = "Leaves Collection", Kind = QuestKind.Normal },
        new QuestEntry { Id = StoryId, Name = "The Lost Map", Kind = QuestKind.History },
        new QuestEntry { Id = GuildId, Name = "Guild Supplies", Kind = QuestKind.Guild }
    ]);

    [TestCase]
    public void The_trade_tax_and_fairy_experience_rewards_show_the_range_of_the_random_part()
    {
        var window = AddWindow();
        var log = new QuestLog();
        log.List(new QuestLogListedEvent([new QuestLogEntry(LeavesId, QuestLogState.InProgress)]));
        log.SetDetails(new QuestDetailsShownEvent(LeavesId, "Leaves Collection", new QuestDetails([],
            QuestRewardMode.All,
            [
                new QuestReward(QuestRewardKind.TradeTax, 30, 20),
                new QuestReward(QuestRewardKind.FairyExperience, 1000, 501),
                new QuestReward(QuestRewardKind.TradeTax, 3, 0)
            ], "Bring me 10 leaves.")));

        window.SetLog(log, NoPins);

        var rows = window.QuestDetails.Rewards.GetChildren().Cast<RewardRow>().ToList();
        AssertThat(rows.Select(row => row.NameLabel.Text).ToArray())
            .IsEqual(new[] { "Trade tax", "Fairy experience", "Trade tax" });
        AssertThat(rows.Select(row => row.AmountLabel.Text).ToArray()).IsEqual(new[] { "30–49", "1,000–1,500", "3" });
    }

    [TestCase]
    public void A_click_on_a_link_of_a_text_objective_reports_the_quest_the_objective_and_the_part()
    {
        var window = AddWindow();
        var clicked = new List<string>();
        var log = new QuestLog();
        log.List(new QuestLogListedEvent([new QuestLogEntry(LeavesId, QuestLogState.InProgress)]));
        log.SetDetails(new QuestDetailsShownEvent(LeavesId, "Leaves Collection", new QuestDetails(
            [new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Look for Merrix at (1118, 3611)")],
            QuestRewardMode.All, [], "Bring me 10 leaves.")));
        window.ObjectiveLinkClicked += (questId, objectiveIndex, partIndex) =>
            clicked.Add($"{questId}:{objectiveIndex}:{partIndex}");
        window.SetLog(log, NoPins);

        window.QuestDetails.Objectives.GetChild<QuestText>(0).EmitSignal(RichTextLabel.SignalName.MetaClicked, "1");

        AssertThat(clicked).ContainsExactly($"{LeavesId}:0:1");
    }

    [TestCase]
    public void A_history_quest_and_a_guild_quest_show_in_their_groups_after_the_normal_quests()
    {
        var window = AddWindow();
        var log = new QuestLog();
        log.List(new QuestLogListedEvent([
            new QuestLogEntry(GuildId, QuestLogState.InProgress),
            new QuestLogEntry(StoryId, QuestLogState.InProgress),
            new QuestLogEntry(LeavesId, QuestLogState.InProgress)
        ]));

        window.SetLog(log, NoPins);

        AssertThat(GroupLines(window)).IsEqual(new[]
        {
            "Quests", "Leaves Collection", "Story quests", "The Lost Map", "Guild quests", "Guild Supplies"
        });
    }

    [TestCase]
    public void A_quest_that_is_not_in_the_quest_table_shows_only_when_the_server_gives_its_name()
    {
        var window = AddWindow();
        var log = LogOf(LeavesId, 0, 900);

        window.SetLog(log, NoPins);

        AssertThat(GroupLines(window)).IsEqual(new[] { "Quests", "Leaves Collection" });

        log.SetDetails(new QuestDetailsShownEvent(900, "Lost Letter", new QuestDetails([], QuestRewardMode.All, [],
            "Find the letter.")));
        window.SetLog(log, NoPins);

        AssertThat(GroupLines(window)).IsEqual(new[] { "Quests", "Leaves Collection", "Lost Letter" });
    }

    [TestCase]
    public async Task An_empty_log_shows_its_text_in_the_middle_of_the_window_body()
    {
        var window = AddWindow();

        window.SetLog(new QuestLog(), NoPins);

        for (var frame = 0; frame < 3; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }

        var body = window.EmptyLabel.GetParent<Control>().GetGlobalRect();
        var label = window.EmptyLabel.GetGlobalRect();

        AssertThat(GroupLines(window)).IsEmpty();
        AssertThat(window.EmptyLabel.Visible).IsTrue();
        AssertThat(window.EmptyLabel.Text).IsEqual("No quests yet.");
        AssertThat(window.EmptyLabel.HorizontalAlignment).IsEqual(HorizontalAlignment.Center);
        AssertThat(window.EmptyLabel.VerticalAlignment).IsEqual(VerticalAlignment.Center);
        AssertThat(label.GetCenter()).IsEqualApprox(body.GetCenter(), Vector2.One);
    }

    [TestCase]
    public void A_log_with_a_quest_hides_the_empty_text()
    {
        var window = AddWindow();

        window.SetLog(LogOf(LeavesId), NoPins);

        AssertThat(window.EmptyLabel.Visible).IsFalse();
    }

    [TestCase]
    public void A_pinned_quest_shows_its_pin_mark_and_unpin_and_the_check_box_shows_auto_pin()
    {
        var window = AddWindow();
        var log = LogOf(LeavesId, StoryId);
        log.Select(StoryId);

        window.SetLog(log, new QuestPins(true, [StoryId]));

        AssertThat(PinMarks(window)).IsEqual(new[] { "Leaves Collection=False", "The Lost Map=True" });
        AssertThat(window.PinButton.Text).IsEqual("Unpin");
        AssertThat(window.PinButton.Disabled).IsFalse();
        AssertThat(window.AutoPinCheckBox.ButtonPressed).IsTrue();
        AssertThat(window.AutoPinCheckBox.Text).IsEqual("Auto-pin new quests");
    }

    [TestCase]
    public void Pin_is_off_for_a_quest_that_is_not_pinned_when_three_quests_are_pinned()
    {
        var window = AddWindow();
        var log = LogOf(LeavesId, StoryId, GuildId, 500);
        log.Select(500);

        window.SetLog(log, new QuestPins(false, [LeavesId, StoryId, GuildId]));

        AssertThat(window.PinButton.Text).IsEqual("Pin");
        AssertThat(window.PinButton.Disabled).IsTrue();
        AssertThat(window.AutoPinCheckBox.ButtonPressed).IsFalse();
    }

    [TestCase]
    public void Pin_reports_the_selected_quest_and_the_check_box_reports_auto_pin()
    {
        var window = AddWindow();
        var pinned = new List<int>();
        var autoPins = new List<bool>();
        var log = LogOf(LeavesId);
        window.PinToggled += pinned.Add;
        window.AutoPinToggled += autoPins.Add;
        window.SetLog(log, NoPins);

        window.PinButton.EmitSignal(BaseButton.SignalName.Pressed);
        window.AutoPinCheckBox.ButtonPressed = true;

        AssertThat(pinned).ContainsExactly(LeavesId);
        AssertThat(autoPins).ContainsExactly(true);
    }

    private static QuestLog LogOf(params int[] questIds)
    {
        var log = new QuestLog();
        log.List(new QuestLogListedEvent(questIds
            .Select(questId => new QuestLogEntry(questId, QuestLogState.InProgress)).ToList()));

        return log;
    }

    private static string[] PinMarks(QuestWindow window)
    {
        return window.Groups.GetChildren()
            .Where(child => !child.IsQueuedForDeletion())
            .OfType<QuestRow>()
            .Select(row => $"{row.TitleLabel.Text}={row.PinMark.Visible}")
            .ToArray();
    }

    private static string[] GroupLines(QuestWindow window)
    {
        return window.Groups.GetChildren()
            .Where(child => !child.IsQueuedForDeletion())
            .Select(child => child is QuestRow row ? row.TitleLabel.Text : ((Label)child).Text)
            .ToArray();
    }

    private static QuestWindow AddWindow()
    {
        var window = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<QuestWindow>())!;
        var host = AutoFree(new Control { Size = new Vector2(1920f, 1080f) })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(host);
        host.AddChild(window);
        window.Setup(new Localizer("en"), new ItemTable([]), Characters,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), Characters),
            TestContent.ServerContent.TextureCache, Quests);

        return window;
    }
}
