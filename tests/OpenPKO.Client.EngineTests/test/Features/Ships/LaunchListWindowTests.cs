using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Ships;

[TestSuite]
[RequireGodotRuntime]
public class LaunchListWindowTests
{
    private const string WindowPath = "res://Features/Ships/LaunchListWindow.tscn";

    private const uint NpcId = 42;

    [TestCase]
    public void Each_ship_shows_its_name_and_its_state_and_a_sunk_ship_cannot_be_selected()
    {
        var window = AddWindow();

        window.Open(NpcId, DockListType.Launch,
        [
            new LaunchListEntry("Old Gull", DockShipState.Sunk, null),
            new LaunchListEntry("Sea Wolf", DockShipState.LowFuel, null),
            new LaunchListEntry("Black Pearl", DockShipState.Ready, null)
        ]);

        var rows = ShownRows(window);

        AssertThat(window.IsOpen).IsTrue();
        AssertThat(rows.Select(row => row.NameLabel.Text)).ContainsExactly("Old Gull", "Sea Wolf", "Black Pearl");
        AssertThat(rows.Select(row => row.TagLabel.Text)).ContainsExactly("Sunk", "Low fuel", "Ready");
        AssertThat(rows.Select(row => row.TagLabel.ThemeTypeVariation.ToString())).ContainsExactly(
            LaunchListStyle.ErrorTag.ToString(), LaunchListStyle.WarningTag.ToString(), LaunchListStyle.Tag.ToString());
        AssertThat(rows[0].Disabled).IsTrue();
        AssertThat(rows[0].NameLabel.ThemeTypeVariation).IsEqual(LaunchListStyle.DisabledName);
    }

    [TestCase]
    public void The_first_ship_that_can_launch_is_selected_and_launch_sends_its_row()
    {
        var window = AddWindow();
        var selected = new List<ShipSelection>();

        window.ShipSelected += (npcId, listType, shipIndex) =>
            selected.Add(new ShipSelection(npcId, (DockListType)listType, shipIndex));
        window.Open(NpcId, DockListType.Launch,
            [new LaunchListEntry("Old Gull", DockShipState.Sunk, null), new LaunchListEntry("Sea Wolf", null, null)]);

        window.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(selected).ContainsExactly(new ShipSelection(NpcId, DockListType.Launch, 1));
        AssertThat(window.IsOpen).IsFalse();
    }

    [TestCase]
    public void Only_sunk_ships_leave_launch_disabled()
    {
        var window = AddWindow();

        window.Open(NpcId, DockListType.Launch, [new LaunchListEntry("Old Gull", DockShipState.Sunk, null)]);

        AssertThat(window.LaunchButton.Disabled).IsTrue();
    }

    [TestCase]
    public void A_shorter_list_hides_the_rows_of_the_last_list()
    {
        var window = AddWindow();

        window.Open(NpcId, DockListType.Launch,
            [new LaunchListEntry("Sea Wolf", null, null), new LaunchListEntry("Black Pearl", null, null)]);
        window.Open(NpcId, DockListType.Launch, [new LaunchListEntry("Old Gull", DockShipState.Ready, null)]);

        AssertThat(ShownRows(window).Select(row => row.NameLabel.Text)).ContainsExactly("Old Gull");
    }

    [TestCase]
    public void The_salvage_list_selects_a_sunk_ship_and_sends_its_list_type()
    {
        var window = AddWindow();
        var selected = new List<ShipSelection>();

        window.ShipSelected += (npcId, listType, shipIndex) =>
            selected.Add(new ShipSelection(npcId, (DockListType)listType, shipIndex));
        window.Open(NpcId, DockListType.Salvage, [new LaunchListEntry("Old Gull", DockShipState.Sunk, null)]);

        AssertThat(window.Frame.Title).IsEqual("Salvage");
        AssertThat(window.LaunchButton.Text).IsEqual("Salvage");
        AssertThat(window.LaunchButton.Disabled).IsFalse();

        window.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(selected).ContainsExactly(new ShipSelection(NpcId, DockListType.Salvage, 0));
    }

    [TestCase]
    public void The_repair_list_titles_the_window_and_leaves_a_sunk_ship_disabled()
    {
        var window = AddWindow();

        window.Open(NpcId, DockListType.Repair, [new LaunchListEntry("Old Gull", DockShipState.Sunk, null)]);

        AssertThat(window.Frame.Title).IsEqual("Repair");
        AssertThat(window.LaunchButton.Text).IsEqual("Repair");
        AssertThat(window.LaunchButton.Disabled).IsTrue();
    }

    [TestCase]
    public void Each_list_type_titles_the_window_and_names_the_action()
    {
        var window = AddWindow();
        var entries = new[] { new LaunchListEntry("Sea Wolf", DockShipState.Damaged, null) };
        var expected = new[]
        {
            new ListText(DockListType.Trade, "Trade"),
            new ListText(DockListType.Launch, "Launch"),
            new ListText(DockListType.Repair, "Repair"),
            new ListText(DockListType.Salvage, "Salvage"),
            new ListText(DockListType.Supply, "Refuel"),
            new ListText(DockListType.Upgrade, "Upgrade")
        };

        foreach (var text in expected)
        {
            window.Open(NpcId, text.ListType, entries);

            AssertThat(window.Frame.Title).IsEqual(text.Words);
            AssertThat(window.LaunchButton.Text).IsEqual(text.Words);
            AssertThat(window.LaunchButton.Disabled).IsFalse();
        }
    }

    [TestCase]
    public void The_supply_and_upgrade_lists_send_their_list_type_for_a_live_ship_and_leave_a_sunk_ship_disabled()
    {
        var window = AddWindow();
        var selected = new List<ShipSelection>();

        window.ShipSelected += (npcId, listType, shipIndex) =>
            selected.Add(new ShipSelection(npcId, (DockListType)listType, shipIndex));

        foreach (var listType in new[] { DockListType.Supply, DockListType.Upgrade })
        {
            window.Open(NpcId, listType,
                [new LaunchListEntry("Old Gull", DockShipState.Sunk, null), new LaunchListEntry("Sea Wolf", null, null)]);

            AssertThat(ShownRows(window)[0].Disabled).IsTrue();

            window.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        AssertThat(selected).ContainsExactly(new ShipSelection(NpcId, DockListType.Supply, 1),
            new ShipSelection(NpcId, DockListType.Upgrade, 1));
    }

    [TestCase]
    public void Cancel_and_the_close_button_close_the_list_and_report_the_npc()
    {
        var window = AddWindow();
        var cancelled = new List<uint>();

        window.Cancelled += cancelled.Add;
        window.Open(NpcId, DockListType.Repair, [new LaunchListEntry("Sea Wolf", null, null)]);
        window.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);
        window.Open(NpcId, DockListType.Repair, [new LaunchListEntry("Sea Wolf", null, null)]);
        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(cancelled).ContainsExactly(NpcId, NpcId);
        AssertThat(window.IsOpen).IsFalse();
    }

    private static List<LaunchListRow> ShownRows(LaunchListWindow window)
    {
        return window.Rows.GetChildren().OfType<LaunchListRow>().Where(row => row.Visible).ToList();
    }

    private static LaunchListWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<LaunchListWindow>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Setup(new CharacterTable([]), null!, new RigTable([]), new ShipTable([]), new ShipPartTable([]),
            new ItemTable([]), null!, new Localizer("en"));

        return AutoFree(window)!;
    }

    private record ListText(DockListType ListType, string Words);

    private record ShipSelection(uint NpcId, DockListType ListType, int ShipIndex);
}
