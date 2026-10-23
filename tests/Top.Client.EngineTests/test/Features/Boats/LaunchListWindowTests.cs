using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using Top.Client.Features.Boats;
using Top.Client.Messages.Boats.Data;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Boats;

[TestSuite]
[RequireGodotRuntime]
public class LaunchListWindowTests
{
    private const string WindowPath = "res://Features/Boats/LaunchListWindow.tscn";

    private const uint NpcId = 42;

    [TestCase]
    public void Each_boat_shows_its_name_and_its_state_and_a_sunk_boat_cannot_be_selected()
    {
        var window = AddWindow();

        window.Open(NpcId,
        [
            new LaunchListEntry("Old Gull", DockBoatState.Sunk, null),
            new LaunchListEntry("Sea Wolf", DockBoatState.LowFuel, null),
            new LaunchListEntry("Black Pearl", DockBoatState.Ready, null)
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
    public void The_first_boat_that_can_launch_is_selected_and_launch_sends_its_row()
    {
        var window = AddWindow();
        var selected = new List<BoatSelection>();

        window.BoatSelected += (npcId, boatIndex) => selected.Add(new BoatSelection(npcId, boatIndex));
        window.Open(NpcId,
            [new LaunchListEntry("Old Gull", DockBoatState.Sunk, null), new LaunchListEntry("Sea Wolf", null, null)]);

        window.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(selected).ContainsExactly(new BoatSelection(NpcId, 1));
        AssertThat(window.IsOpen).IsFalse();
    }

    [TestCase]
    public void Only_sunk_boats_leave_launch_disabled()
    {
        var window = AddWindow();

        window.Open(NpcId, [new LaunchListEntry("Old Gull", DockBoatState.Sunk, null)]);

        AssertThat(window.LaunchButton.Disabled).IsTrue();
    }

    [TestCase]
    public void A_shorter_list_hides_the_rows_of_the_last_list()
    {
        var window = AddWindow();

        window.Open(NpcId,
            [new LaunchListEntry("Sea Wolf", null, null), new LaunchListEntry("Black Pearl", null, null)]);
        window.Open(NpcId, [new LaunchListEntry("Old Gull", DockBoatState.Ready, null)]);

        AssertThat(ShownRows(window).Select(row => row.NameLabel.Text)).ContainsExactly("Old Gull");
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

    private record BoatSelection(uint NpcId, int BoatIndex);
}
