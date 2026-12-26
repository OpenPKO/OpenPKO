using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Quests;

[TestSuite]
[RequireGodotRuntime]
public class QuestCardTests
{
    private const string ScenePath = "res://Features/Quests/QuestCard.tscn";

    private const int LeavesId = 721;

    private const int OtherId = 722;

    [TestCase]
    public void A_click_on_the_strip_of_a_quest_in_progress_folds_the_card()
    {
        var card = AddCard(QuestLogState.InProgress);
        var folded = new List<int>();
        var opened = new List<int>();
        card.CollapseToggled += folded.Add;
        card.OpenRequested += opened.Add;

        card.Strip.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(folded).ContainsExactly(LeavesId);
        AssertThat(opened).IsEmpty();
    }

    [TestCase(QuestLogState.Complete)]
    [TestCase(QuestLogState.Failed)]
    public void A_click_on_the_strip_of_an_ended_quest_asks_to_open_the_quest(QuestLogState state)
    {
        var card = AddCard(state);
        var folded = new List<int>();
        var opened = new List<int>();
        card.CollapseToggled += folded.Add;
        card.OpenRequested += opened.Add;

        card.Strip.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(card.Strip.Disabled).IsFalse();
        AssertThat(card.Body.Visible).IsFalse();
        AssertThat(opened).ContainsExactly(LeavesId);
        AssertThat(folded).IsEmpty();
    }

    [TestCase]
    public async Task The_meter_is_inside_the_card_border_and_its_bottom_corners_follow_the_card()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var border = context.Get(ThemeRegistry.BorderWidth);
        var innerRadius = context.Get(ThemeRegistry.ControlRadius) - border;
        var card = AddCard(QuestLogState.InProgress);

        for (var frame = 0; frame < 3; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }

        var cardRect = card.GetGlobalRect();
        var clipRect = card.MeterClip.GetGlobalRect();
        var mask = (StyleBoxFlat)card.MeterClip.GetThemeStylebox("panel");

        AssertThat(card.Meter.Visible && card.MeterFrame.Visible).IsTrue();
        AssertThat(card.MeterClip.ClipChildren).IsEqual(CanvasItem.ClipChildrenMode.Only);
        AssertThat(card.Meter.GetGlobalRect().Position.X).IsEqual(clipRect.Position.X);
        AssertThat(card.Meter.GetGlobalRect().End).IsEqual(clipRect.End);
        AssertThat(clipRect.Position.X - cardRect.Position.X).IsEqual(border);
        AssertThat(cardRect.End.X - clipRect.End.X).IsEqual(border);
        AssertThat(cardRect.End.Y - clipRect.End.Y).IsEqual(border);
        AssertThat(mask.CornerRadiusBottomLeft).IsEqual(innerRadius);
        AssertThat(mask.CornerRadiusBottomRight).IsEqual(innerRadius);
        AssertThat(mask.ExpandMarginTop).IsEqual(0);
        AssertThat(clipRect.Size.Y).IsGreaterEqual(innerRadius);
    }

    [TestCase]
    public void A_flash_stays_when_the_card_gets_the_same_quest_again()
    {
        var card = AddCard(QuestLogState.InProgress);

        card.FlashObjective(0);
        card.SetQuest(LeavesId, "Leaves Collection", QuestLogState.InProgress, LeavesLines(4), isCollapsed: false);

        AssertThat(CountOf(card).Text).IsEqual("4/10");
        AssertThat(CountOf(card).HasThemeColorOverride("font_color")).IsTrue();
    }

    [TestCase]
    public void A_flash_stops_when_the_card_gets_another_quest()
    {
        var card = AddCard(QuestLogState.InProgress);

        card.FlashObjective(0);
        card.SetQuest(OtherId, "Leaves Collection", QuestLogState.InProgress, LeavesLines(4), isCollapsed: false);

        AssertThat(CountOf(card).HasThemeColorOverride("font_color")).IsFalse();
    }

    private static Label CountOf(QuestCard card)
    {
        return card.Objectives.GetChild(0).GetChild<Label>(1);
    }

    private static ObjectiveLine[] LeavesLines(int currentCount)
    {
        return [new ObjectiveLine(new LocalizedText("quest.objective.item"), string.Empty, currentCount, 10)];
    }

    private static QuestCard AddCard(QuestLogState state)
    {
        var card = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<QuestCard>())!;
        card.Theme = TestTheme.Navy;
        var host = AutoFree(new Control { Size = new Vector2(1920f, 1080f) })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(host);
        host.AddChild(card);
        card.Setup(new Localizer("en"));
        card.SetQuest(LeavesId, "Leaves Collection", state, LeavesLines(3), isCollapsed: false);

        return card;
    }
}
