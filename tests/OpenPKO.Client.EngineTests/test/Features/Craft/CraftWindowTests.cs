using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Craft;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Craft;

[TestSuite]
[RequireGodotRuntime]
public class CraftWindowTests
{
    private const string WindowPath = "res://Features/Craft/CraftWindow.tscn";

    private const uint PlayerId = 22;

    private const uint NpcId = 2_952_796_583;

    private const int FairyId = 183;

    private const int BlueprintId = 2_300;

    private const int GoatHornId = 4_423;

    private const int AshWoodStripId = 3_999;

    private const int ElvenFruitId = 3_116;

    private const int ShipFlamerId = 1_143;

    private const int FairyBag = 0;

    private const int BlueprintBag = 1;

    private const int CookingBlueprintBag = 2;

    private const int CraftingBlueprintBag = 3;

    private const int GoatHornBag = 4;

    private const int AshWoodStripBag = 5;

    private const int ElvenFruitBag = 6;

    private const int ShipFlamerBag = 7;

    private const int FairySlot = 0;

    private const int BlueprintSlot = 1;

    private const int CookingBlueprintId = 2_302;

    private const int CraftingBlueprintId = 2_301;

    private const int SettleFrames = 4;

    private static readonly TimeSpan RunTime = TimeSpan.FromSeconds(10);

    private static readonly Vector2 WindowPosition = new(120, 80);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = FairyId, Name = "Fairy of Life", TypeId = 59, MaxStackSize = 1 },
        new ItemEntry { Id = BlueprintId, Name = "Manufacturing Blueprint", TypeId = 69, MaxStackSize = 1 },
        new ItemEntry { Id = GoatHornId, Name = "Pointed Goat Horn", TypeId = 41, MaxStackSize = 99 },
        new ItemEntry { Id = AshWoodStripId, Name = "Ash Wood Strip", TypeId = 41, MaxStackSize = 99 },
        new ItemEntry { Id = ElvenFruitId, Name = "Elven Fruit", TypeId = 31, MaxStackSize = 99 },
        new ItemEntry { Id = ShipFlamerId, Name = "Ship Flamer Lv1", TypeId = 71, MaxStackSize = 99 },
        new ItemEntry { Id = CookingBlueprintId, Name = "Cooking Blueprint", TypeId = 69, MaxStackSize = 1 },
        new ItemEntry { Id = CraftingBlueprintId, Name = "Crafting Blueprint", TypeId = 69, MaxStackSize = 1 },
    ]);

    private CraftSession _session = null!;

    private CharacterInventory _inventory = null!;

    [BeforeTest]
    public void OpenSession()
    {
        _session = new CraftSession();
        _session.Open(CraftSkill.Manufacturing, NpcId);
        _inventory = BuildInventory();
    }

    [TestCase]
    public async Task A_manufacturing_session_opens_the_window_with_its_slots_the_quality_game_and_the_repeat_count()
    {
        var window = AddWindow();

        await Settle();

        AssertThat(window.TitleLabel.Text).IsEqual("Manufacturing");
        AssertThat(window.SetupRow.GetChildren().OfType<CraftSlot>().Select(slot => slot.Caption.Text).ToArray())
            .ContainsExactly("Fairy", "Blueprint", "Tool");
        AssertThat(MaterialSlots(window).Select(slot => slot.Caption.Text).ToArray())
            .ContainsExactly("Material 1", "Material 2", "Material 3");
        AssertThat(window.Product.Visible).IsTrue();
        AssertThat(window.GamePanel.Title.Text).IsEqual("Quality");
        AssertThat(window.RepeatRow.Visible).IsTrue();
        AssertThat(window.RepeatCountText.Text).IsEqual("1");
        AssertThat(window.StartButton.Disabled).IsTrue();
        AssertThat(window.StopButton.Disabled).IsTrue();
        AssertThat(window.StopButton.Visible).IsTrue();
        AssertThat(window.BigButton.Visible).IsFalse();
        AssertThat(window.SmallButton.Visible).IsFalse();
        AssertThat(window.CloseButton.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_blueprint_names_the_materials_and_the_product_with_the_bag_count_against_all_the_runs()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        _session.AddRun();

        var window = AddWindow();

        await Settle();

        AssertThat(MaterialSlots(window).Select(slot => slot.Caption.Text).ToArray())
            .ContainsExactly("Pointed Goat Horn", "Ash Wood Strip", "Elven Fruit");
        AssertThat(MaterialSlots(window).Select(slot => slot.Cell.Count.Text).ToArray())
            .ContainsExactly("15/10", "4/6", "6/2");
        AssertThat(MaterialSlots(window).Select(slot => slot.Cell.Count.ThemeTypeVariation).Distinct().ToArray())
            .ContainsExactly(CraftWindowStyle.EmptySlotCounter);
        AssertThat(window.Product.Caption.Text).IsEqual("Ship Flamer Lv1");
        AssertThat(window.RepeatCountText.Text).IsEqual("2");
        AssertThat(window.StartButton.Disabled).IsFalse();
    }

    [TestCase]
    public async Task A_material_in_its_slot_counts_the_bag_in_the_warning_colour_when_the_stack_is_short()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        _session.PutInFreeSlot(GoatHornBag, _inventory, Items);
        _session.PutInFreeSlot(AshWoodStripBag, _inventory, Items);
        _session.AddRun();

        var window = AddWindow();

        await Settle();

        AssertThat(MaterialSlots(window).Select(slot => slot.Cell.Count.ThemeTypeVariation).ToArray())
            .ContainsExactly(CraftWindowStyle.SlotCounter, CraftWindowStyle.ShortSlotCounter,
                CraftWindowStyle.EmptySlotCounter);
    }

    [TestCase]
    public async Task The_window_keeps_its_height_when_the_blueprint_names_the_materials()
    {
        var window = AddWindow();

        await Settle();

        var empty = window.GetCombinedMinimumSize().Y;

        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        window.SetSession(_session, _inventory);
        await Settle();

        AssertThat(window.GetCombinedMinimumSize().Y).IsEqual(empty);
    }

    [TestCase]
    public async Task A_made_product_shows_its_stack_count_as_the_bag_does()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        RunToResult(ShipFlamerBag, "11");

        var window = AddWindow();

        await Settle();

        AssertThat(window.Product.Caption.Text).IsEqual("Ship Flamer Lv1");
        AssertThat(window.Product.Cell.Count.Text).IsEqual("4");
    }

    [TestCase]
    public async Task The_result_leaves_the_game_when_the_player_changes_a_slot_and_the_product_stays()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        _session.PutInFreeSlot(FairyBag, _inventory, Items);
        RunToResult(ShipFlamerBag, "11");

        var window = AddWindow();

        await Settle();

        AssertThat(window.GamePanel.ResultLabel.Visible).IsTrue();
        AssertThat(QualityWordOf(window).Text).IsEqual("Perfect");

        _session.Take(FairySlot);
        window.SetSession(_session, _inventory);
        await Settle();

        AssertThat(window.GamePanel.ResultLabel.Visible).IsFalse();
        AssertThat(QualityWordOf(window).Text).IsEqual("—");
        AssertThat(window.Product.Cell.Count.Text).IsEqual("4");
    }

    [TestCase]
    public async Task A_run_locks_the_window_and_turns_on_stop()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        _session.Start();
        _session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, TimeSpan.FromSeconds(10), string.Empty));

        var window = AddWindow();

        await Settle();

        AssertThat(window.CloseButton.Visible).IsFalse();
        AssertThat(window.Note).IsEqual("Running");
        AssertThat(window.StopButton.Disabled).IsFalse();
        AssertThat(window.StartButton.Disabled).IsTrue();
        AssertThat(window.MoreRunsButton.Disabled).IsTrue();
        AssertThat(window.GamePanel.Time.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_start_that_waits_for_the_run_time_hides_the_close_button()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        _session.Start();

        var window = AddWindow();

        await Settle();

        AssertThat(window.CloseButton.Visible).IsFalse();
        AssertThat(window.StartButton.Disabled).IsTrue();
    }

    [TestCase]
    public async Task A_result_shows_the_quality_word_and_quality_0_shows_the_fail_word()
    {
        _session.Put(BlueprintSlot, BlueprintBag, _inventory, Items);
        _session.Start();
        _session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, TimeSpan.FromSeconds(10), string.Empty));
        _session.Stop();
        _session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, null, string.Empty), _inventory, Items);

        var window = AddWindow();

        await Settle();

        AssertThat(QualityWordOf(window).Text).IsEqual("Failed");
        AssertThat(window.GamePanel.ResultLabel.Text).IsEqual("Failed");
    }

    [TestCase]
    public async Task A_bag_item_dropped_before_the_blueprint_shows_the_blueprint_message_and_puts_nothing()
    {
        var window = AddWindow();
        var drops = new List<int>();
        var rejections = new List<string>();

        window.SlotDropped += (slot, _) => drops.Add(slot);
        window.SlotRejected += rejections.Add;
        await Settle();

        await DropBagItem(window, FairyBag, SlotCell(window, FairySlot));

        AssertThat(drops).IsEmpty();
        AssertThat(rejections).ContainsExactly("Please insert blueprint!");
    }

    [TestCase]
    public async Task A_blueprint_dropped_on_the_blueprint_slot_requests_the_put()
    {
        var window = AddWindow();
        var drops = new List<int>();

        window.SlotDropped += (slot, bagSlot) => drops.Add(slot * 100 + bagSlot);
        await Settle();

        await DropBagItem(window, BlueprintBag, SlotCell(window, BlueprintSlot));

        AssertThat(drops).ContainsExactly(BlueprintSlot * 100 + BlueprintBag);
    }

    [TestCase]
    public async Task A_cooking_run_fills_the_timing_bar_that_has_the_mark_at_75_percent_and_turns_on_stop()
    {
        StartRun(CraftSkill.Cooking, CookingBlueprintBag, BlueprintSlot);

        var window = AddWindow();

        await Settle();
        _session.TickRun(TimeSpan.FromSeconds(5));
        await Settle();

        var game = window.GamePanel.GameArea.GetChild<CookingGame>(0);
        var bar = game.Bar.GetGlobalRect();
        var mark = (game.Mark.GetGlobalRect().GetCenter().X - bar.Position.X) / bar.Size.X;

        AssertThat(window.TitleLabel.Text).IsEqual("Cooking");
        AssertThat(window.RepeatRow.Visible).IsFalse();
        AssertThat(window.StopButton.Visible).IsTrue();
        AssertThat(window.StopButton.Disabled).IsFalse();
        AssertThat(window.BigButton.Visible).IsFalse();
        AssertThat(game.Bar.Value).IsBetween(0.49, 0.51);
        AssertThat(mark).IsBetween(0.74f, 0.76f);
        AssertThat(game.MarkCaption.Text).IsEqual("75 %");
    }

    [TestCase]
    public async Task A_crafting_run_turns_on_big_and_small_in_place_of_stop()
    {
        StartRun(CraftSkill.Crafting, CraftingBlueprintBag, BlueprintSlot);

        var window = AddWindow();
        var bets = new List<bool>();

        window.BetRequested += bets.Add;
        await Settle();

        AssertThat(window.TitleLabel.Text).IsEqual("Crafting");
        AssertThat(window.StopButton.Visible).IsFalse();
        AssertThat(window.BigButton.Visible).IsTrue();
        AssertThat(window.SmallButton.Visible).IsTrue();
        AssertThat(window.BigButton.Disabled).IsFalse();
        AssertThat(window.BigButton.Text).IsEqual("Big");
        AssertThat(window.SmallButton.Text).IsEqual("Small");

        window.BigButton.EmitSignal(BaseButton.SignalName.Pressed);
        window.SmallButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(bets).ContainsExactly(true, false);
    }

    [TestCase]
    public async Task A_crafting_result_shows_the_dice_of_the_server_and_their_sum()
    {
        StartRun(CraftSkill.Crafting, CraftingBlueprintBag, BlueprintSlot);
        _session.Bet(true);
        _session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Crafting, null, "6,5,4"), _inventory, Items);

        var window = AddWindow();

        await Settle();

        var game = window.GamePanel.GameArea.GetChild<CraftingGame>(0);

        AssertThat(new[] { game.FirstDie.Face, game.SecondDie.Face, game.ThirdDie.Face }).ContainsExactly(6, 5, 4);
        AssertThat(game.Sum.Text).IsEqual("Sum 15");
        AssertThat(window.BigButton.Disabled).IsTrue();
    }

    [TestCase]
    public async Task An_analyze_window_puts_the_equipment_and_the_catalyst_in_the_material_row_with_no_product()
    {
        _session.Open(CraftSkill.Analyze, NpcId);

        var window = AddWindow();

        await Settle();

        AssertThat(window.TitleLabel.Text).IsEqual("Analyze");
        AssertThat(window.SetupRow.GetChildren().OfType<CraftSlot>().Select(slot => slot.Caption.Text).ToArray())
            .ContainsExactly("Fairy", "Tool");
        AssertThat(MaterialSlots(window).Select(slot => slot.Caption.Text).ToArray())
            .ContainsExactly("Equipment", "Catalyst");
        AssertThat(window.Product.Visible).IsFalse();
        AssertThat(window.ProductArrow.Visible).IsFalse();
        AssertThat(window.RepeatRow.Visible).IsFalse();
        AssertThat(window.StopButton.Visible).IsTrue();
    }

    [TestCase]
    public async Task An_analyze_run_shows_the_target_left_and_a_rolling_number_right_then_the_server_number()
    {
        StartRun(CraftSkill.Analyze, FairyBag, FairySlot, "54321");

        var window = AddWindow();

        await Settle();

        var game = window.GamePanel.GameArea.GetChild<AnalyzeGame>(0);

        AssertThat(game.Target.Text).IsEqual("54321");
        AssertThat(int.Parse(game.Number.Text, CultureInfo.InvariantCulture)).IsBetween(10_000, 99_999);

        _session.Stop();
        _session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Analyze, null, "12345"), _inventory, Items);
        window.SetSession(_session, _inventory);
        await Settle();

        AssertThat(game.Target.Text).IsEqual("54321");
        AssertThat(game.Number.Text).IsEqual("12345");
    }

    private static CraftSlot[] MaterialSlots(CraftWindow window)
    {
        return window.MaterialRow.GetChildren().OfType<CraftSlot>().ToArray();
    }

    private static ItemCell SlotCell(CraftWindow window, int slot)
    {
        return window.SetupRow.GetChildren().OfType<CraftSlot>().ElementAt(slot).Cell;
    }

    private static Label QualityWordOf(CraftWindow window)
    {
        return window.GamePanel.GameArea.GetChild<ManufacturingGame>(0).QualityWord;
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static async Task DropBagItem(Control owner, int bagSlot, Control target)
    {
        var viewport = owner.GetViewport();
        var start = new Vector2(4, 4);
        var end = target.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        owner.ForceDrag(new DragPayload { Source = DragSource.Bag, Slot = bagSlot }, new Control());
        await MoveMouse(viewport, start, end, MouseButtonMask.Left);
        await MoveMouse(viewport, end, end, MouseButtonMask.Left);
        viewport.PushInput(new InputEventMouseButton
        {
            Position = end, GlobalPosition = end, ButtonIndex = MouseButton.Left, Pressed = false,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task MoveMouse(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static CharacterInventory BuildInventory()
    {
        var player = BuildPlayer();
        var bag = new BagSync(24,
        [
            new BagSlot(FairyBag, new BagItem(FairyId, 0, 1, 100, 100, 240, 240, 0, true, true, false, 0, 0, 0,
                new Dictionary<CharacterStat, float>())),
            new BagSlot(BlueprintBag, Blueprint(BlueprintId)),
            new BagSlot(CookingBlueprintBag, Blueprint(CookingBlueprintId)),
            new BagSlot(CraftingBlueprintBag, Blueprint(CraftingBlueprintId)),
            new BagSlot(GoatHornBag, Stack(GoatHornId, 15)),
            new BagSlot(AshWoodStripBag, Stack(AshWoodStripId, 4)),
            new BagSlot(ElvenFruitBag, Stack(ElvenFruitId, 6)),
            new BagSlot(ShipFlamerBag, Stack(ShipFlamerId, 4)),
        ]);

        return new CharacterInventory(new MapEnteredEvent("magicsea", EnterType.Carry, player, bag, false,
            new BagItem?[CharacterInventory.EquipmentSlotCount], [], player.WorldId));
    }

    private static BagItem Stack(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static BagItem Blueprint(int blueprintId)
    {
        return new BagItem(blueprintId, 0, 1, 0, 0, 9, 101, 0, true, true, false, 0, 50_030_010, 0,
            new Dictionary<CharacterStat, float>
            {
                [CharacterStat.Strength] = GoatHornId, [CharacterStat.Constitution] = AshWoodStripId,
                [CharacterStat.Accuracy] = ElvenFruitId, [CharacterStat.Agility] = ShipFlamerId,
                [CharacterStat.Spirit] = 6,
            }, RawDurability: 1, RawMaxDurability: 1);
    }

    private void RunToResult(int productBagSlot, string text)
    {
        _session.Start();
        _session.ReceiveRun(new CraftRunStartedEvent(_session.Skill, RunTime, string.Empty));
        _session.Stop();
        _session.ReceiveResult(new CraftFinishedEvent(_session.Skill, productBagSlot, text), _inventory, Items);
    }

    private void StartRun(CraftSkill skill, int bagSlot, int slot, string runText = "")
    {
        _session.Open(skill, NpcId);
        _session.Put(slot, bagSlot, _inventory, Items);
        _session.Start();
        _session.ReceiveRun(new CraftRunStartedEvent(skill, RunTime, runText));
    }

    private static CharacterState BuildPlayer()
    {
        return new CharacterState(PlayerId, CharacterControlType.Player, 1, "Anne",
            System.Numerics.Vector2.Zero, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5,
            1_000, 0f, null, null, PlayerId, "Anne");
    }

    private CraftWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<CraftWindow>();

        window.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(Items,
            new ItemTooltipMapper(Items, new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            TestContent.ServerContent.TextureCache, new Localizer("en"));
        window.SetPlayer(BuildPlayer());
        window.SetSession(_session, _inventory);
        window.Show();

        return AutoFree(window)!;
    }
}
