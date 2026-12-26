using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Ships;

[TestSuite]
[RequireGodotRuntime]
public class ShipInfoWindowTests
{
    private const string WindowPath = "res://Features/Ships/ShipInfoWindow.tscn";

    private const uint ShipId = 7;

    private const int Capacity = 8;

    private const int RumItemId = 3_100;

    private const int ShipDeedItemId = 3_988;

    private const int ShipDeedTypeId = 43;

    private const int DragSteps = 6;

    private const int SettleFrames = 4;

    private static readonly Vector2 WindowPosition = new(120, 80);

    [TestCase]
    public void An_opened_window_shows_the_ship_name_its_ship_type_and_its_level()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip() with { Level = 24 }, BuildCargo());

        AssertThat(window.IsOpen).IsTrue();
        AssertThat(window.Title).IsEqual("Black Pearl");
        AssertThat(window.Note).IsEqual("Phantom Galley");
        AssertThat(window.LevelLabel.Text).IsEqual("LV 24");
    }

    [TestCase]
    public void An_opened_window_shows_the_stats_of_the_ship_info()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip(), BuildCargo());

        AssertThat(ShownStats(window)).ContainsExactly("120 - 148", "86", "600", "100", "420", "2 / 8");
    }

    [TestCase]
    public void An_opened_window_shows_the_durability_the_fuel_and_the_experience_of_the_ship()
    {
        var window = AddWindow();

        window.Open(BuildInfo(),
            BuildShip() with
            {
                Hp = 1800, MaxHp = 2400, Sp = 450, MaxSp = 900, Experience = 150, LevelThreshold = 100,
                NextLevelThreshold = 200,
            }, BuildCargo());

        AssertThat(window.DurabilityLabel.Text).IsEqual("1800 / 2400");
        AssertThat(window.DurabilityBar.Ratio).IsEqual(0.75f);
        AssertThat(window.FuelLabel.Text).IsEqual("450 / 900");
        AssertThat(window.FuelBar.Ratio).IsEqual(0.5f);
        AssertThat(window.ExperienceRow.Visible).IsTrue();
        AssertThat(window.ExperienceLabel.Text).IsEqual("50.00%");
    }

    [TestCase]
    public void A_ship_with_no_level_thresholds_shows_no_experience()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip() with { LevelThreshold = 0, NextLevelThreshold = 0 }, BuildCargo());

        AssertThat(window.ExperienceRow.Visible).IsFalse();
    }

    [TestCase]
    public void A_new_state_of_the_ship_updates_an_open_window()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        window.ShowShip(BuildShip() with { Hp = 600, MaxHp = 2400 });

        AssertThat(window.DurabilityLabel.Text).IsEqual("600 / 2400");
    }

    [TestCase]
    public void The_cargo_shows_one_cell_for_each_slot_of_the_capacity_and_the_used_count()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip(), BuildCargo());

        AssertThat(ShownCells(window).Count).IsEqual(Capacity);
        AssertThat(window.CargoCount.Text).IsEqual("2 / 8");
    }

    [TestCase]
    public void A_cargo_change_updates_the_count_of_an_open_window()
    {
        var window = AddWindow();
        var cargo = BuildCargo();

        window.Open(BuildInfo(), BuildShip(), cargo);
        cargo.Change(new BagSync(null, [new BagSlot(5, BuildItem())]));
        window.ShowCargo(cargo);

        AssertThat(window.CargoCount.Text).IsEqual("3 / 8");
    }

    [TestCase]
    public void A_change_of_another_cargo_does_not_update_the_open_window()
    {
        var window = AddWindow();
        var other = new ShipCargo(ShipId + 1);

        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        other.Change(new BagSync(Capacity, [new BagSlot(0, BuildItem())]));
        window.ShowCargo(other);

        AssertThat(window.CargoCount.Text).IsEqual("2 / 8");
    }

    [TestCase]
    public void A_ship_capacity_gives_the_cells_of_a_cargo_the_server_did_not_size()
    {
        var window = AddWindow();

        window.Open(BuildInfo() with { CargoCapacity = 5 }, BuildShip(), new ShipCargo(ShipId));

        AssertThat(ShownCells(window).Count).IsEqual(5);
        AssertThat(window.CargoCount.Text).IsEqual("0 / 5");
    }

    [TestCase]
    public void A_smaller_cargo_hides_the_cells_beyond_its_capacity()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        window.Open(BuildInfo() with { CargoCapacity = 3 }, BuildShip(), new ShipCargo(ShipId + 1));

        AssertThat(ShownCells(window).Count).IsEqual(3);
    }

    [TestCase]
    public void The_close_button_closes_the_window()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.IsOpen).IsFalse();
    }

    [TestCase]
    public void A_closed_window_ignores_a_new_state_of_the_ship()
    {
        var window = AddWindow();

        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        window.Close();
        window.ShowShip(BuildShip() with { Hp = 600, MaxHp = 2400 });

        AssertThat(window.IsOpen).IsFalse();
        AssertThat(window.DurabilityLabel.Text).IsNotEqual("600 / 2400");
    }

    [TestCase]
    public async Task Dragging_a_cargo_item_to_another_cell_requests_a_move()
    {
        var window = AddWindow();
        var moves = new List<CargoMove>();

        window.CargoItemMoveRequested += (source, destination) => moves.Add(new CargoMove(source, destination));
        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        await Settle();

        await Drag(CellAt(window, 0), CellAt(window, 5).GetGlobalRect().GetCenter());

        AssertThat(moves).ContainsExactly(new CargoMove(0, 5));
    }

    [TestCase]
    public async Task Dragging_a_stack_with_shift_held_asks_for_the_count_and_requests_a_split()
    {
        var window = AddWindow();
        var splits = new List<CargoSplit>();

        window.CargoItemSplitRequested += (source, count, destination) =>
            splits.Add(new CargoSplit(source, count, destination));
        window.Open(BuildInfo(), BuildShip(), BuildCargo(BuildItem(RumItemId, 6)));
        await Settle();

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = true });
        await Drag(CellAt(window, 0), CellAt(window, 5).GetGlobalRect().GetCenter());
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = false });

        AssertThat(window.QuantityPopup.Visible).IsTrue();
        window.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(splits).ContainsExactly(new CargoSplit(0, 3, 5));
    }

    [TestCase]
    public async Task Dragging_an_item_out_of_the_window_asks_before_it_requests_a_throw()
    {
        var window = AddWindow();
        var throws = new List<CargoThrow>();

        window.CargoItemThrowRequested += (source, count) => throws.Add(new CargoThrow(source, count));
        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        await Settle();

        await Drag(CellAt(window, 0), OutsidePoint());

        AssertThat(window.ConfirmPopup.Visible).IsTrue();
        AssertThat(throws).IsEmpty();

        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(throws).ContainsExactly(new CargoThrow(0, 1));
    }

    [TestCase]
    public async Task Dragging_a_stack_out_of_the_window_asks_for_the_count_to_throw()
    {
        var window = AddWindow();
        var throws = new List<CargoThrow>();

        window.CargoItemThrowRequested += (source, count) => throws.Add(new CargoThrow(source, count));
        window.Open(BuildInfo(), BuildShip(), BuildCargo(BuildItem(RumItemId, 4)));
        await Settle();

        await Drag(CellAt(window, 0), OutsidePoint());

        AssertThat(window.QuantityPopup.Visible).IsTrue();

        window.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(throws).ContainsExactly(new CargoThrow(0, 4));
    }

    [TestCase]
    public async Task Throwing_a_ship_deed_asks_whether_to_discard_the_deed_for_any_stack_size()
    {
        var window = AddWindow();
        var throws = new List<CargoThrow>();

        window.CargoItemThrowRequested += (source, count) => throws.Add(new CargoThrow(source, count));
        window.Open(BuildInfo(), BuildShip(), BuildCargo(BuildItem(ShipDeedItemId, 3)));
        await Settle();

        await Drag(CellAt(window, 0), OutsidePoint());

        AssertThat(window.QuantityPopup.Visible).IsFalse();
        AssertThat(window.ConfirmPopup.MessageLabel.Text)
            .IsEqual("Throw the vessel deed away? The ship loses its level and experience.");

        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(throws).ContainsExactly(new CargoThrow(0, 1));
    }

    [TestCase]
    public async Task A_closed_window_drops_the_open_question_about_a_throw()
    {
        var window = AddWindow();
        var throws = new List<CargoThrow>();

        window.CargoItemThrowRequested += (source, count) => throws.Add(new CargoThrow(source, count));
        window.Open(BuildInfo(), BuildShip(), BuildCargo());
        await Settle();
        await Drag(CellAt(window, 0), OutsidePoint());

        window.Close();
        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.ConfirmPopup.Visible).IsFalse();
        AssertThat(throws).IsEmpty();
    }

    private static ItemCell CellAt(ShipInfoWindow window, int slot)
    {
        return window.CargoGrid.GetChild<ItemCell>(slot);
    }

    private static Vector2 OutsidePoint()
    {
        return new Vector2(4, 4);
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static async Task Drag(Control source, Vector2 target)
    {
        var viewport = source.GetViewport();
        var start = source.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        await ISceneRunner.SyncProcessFrame;

        viewport.PushInput(ButtonEvent(start, true), true);

        var previous = start;

        for (var step = 1; step <= DragSteps; step++)
        {
            var position = start.Lerp(target, step / (float)DragSteps) + new Vector2(0, step == 1 ? 12 : 0);

            await MoveMouse(viewport, previous, position, MouseButtonMask.Left);

            previous = position;
        }

        await MoveMouse(viewport, previous, target, MouseButtonMask.Left);

        viewport.PushInput(ButtonEvent(target, false), true);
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

    private static InputEventMouseButton ButtonEvent(Vector2 position, bool isPressed)
    {
        return new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = MouseButton.Left, Pressed = isPressed,
            ButtonMask = isPressed ? MouseButtonMask.Left : 0,
        };
    }

    private static List<string> ShownStats(ShipInfoWindow window)
    {
        return window.Stats.GetChildren().Select(row => ((Label)row.GetChild(1)).Text).ToList();
    }

    private static List<ItemCell> ShownCells(ShipInfoWindow window)
    {
        return window.CargoGrid.GetChildren().OfType<ItemCell>().Where(cell => cell.Visible).ToList();
    }

    private static ShipInfo BuildInfo()
    {
        return new ShipInfo(ShipId, "Black Pearl", "Phantom Galley", 120, 148, 420, 600, 86, 100, Capacity);
    }

    private static CharacterState BuildShip()
    {
        return new CharacterState(ShipId, CharacterControlType.Player, 310, "Black Pearl",
            System.Numerics.Vector2.Zero, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0,
            0, 4.8f, null, new ShipLook(1, 2, 3), 20, "Seawind");
    }

    private static ShipCargo BuildCargo()
    {
        return BuildCargo(BuildItem());
    }

    private static ShipCargo BuildCargo(BagItem first)
    {
        var cargo = new ShipCargo(ShipId);

        cargo.Change(new BagSync(Capacity, [new BagSlot(0, first), new BagSlot(1, BuildItem())]));

        return cargo;
    }

    private static BagItem BuildItem()
    {
        return BuildItem(RumItemId, 1);
    }

    private static BagItem BuildItem(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static ShipInfoWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<ShipInfoWindow>();
        var characters = new CharacterTable([]);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(characters, null!, new RigTable([]), new ShipTable([]), new ShipPartTable([]),
            new ItemTable(
            [
                new ItemEntry { Id = RumItemId, Name = "Rum", TypeId = 1, MaxStackSize = 20, CanThrow = true },
                new ItemEntry { Id = ShipDeedItemId, Name = "Vessel Deed", TypeId = ShipDeedTypeId, CanThrow = true },
            ]),
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]),
                characters),
            null!, new Localizer("en"));
        window.Hide();

        return AutoFree(window)!;
    }

    private record CargoMove(int Source, int Destination);

    private record CargoSplit(int Source, int Count, int Destination);

    private record CargoThrow(int Source, int Count);
}
