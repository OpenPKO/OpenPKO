using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Ships;

[TestSuite]
[RequireGodotRuntime]
public class ShipBuildWindowTests
{
    private const string WindowPath = "res://Features/Ships/ShipBuildWindow.tscn";

    private static readonly Vector2 WindowPosition = new(120, 80);

    [TestCase]
    public void An_opened_window_shows_the_ship_type_the_parts_the_stats_and_the_cost()
    {
        var window = AddWindow();

        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));

        AssertThat(window.IsOpen).IsTrue();
        AssertThat(window.Title).IsEqual("Build a ship");
        AssertThat(window.Note).IsEqual("Swordfish");
        AssertThat(ShownParts(window)).ContainsExactly("Bio Swordfish Hull", "Bio Thrash 100", "Light Battleship Bow",
            "OSM Penetrating Cannon", "Fishing Net");
        AssertThat(ShownStats(window)).ContainsExactly("202 - 303", "100", "4860", "88", "1200", "1", "450", "24");
        AssertThat(window.CostLabel.Text).IsEqual("29,490");
        AssertThat(window.CostChangeLabel.Visible).IsFalse();
        AssertThat(StatRows(window).All(row => row.ChangeLabel.Text.Length == 0)).IsTrue();
    }

    [TestCase]
    public void A_stat_bar_shows_the_value_against_the_best_value_that_the_parts_of_the_ship_give()
    {
        var window = AddWindow();

        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));

        AssertThat(StatRow(window, 0).Bar.Ratio).IsEqual(303f / 341f);
        AssertThat(StatRow(window, 2).Bar.Ratio).IsEqual(1f);
        AssertThat(StatRow(window, 4).Bar.Ratio).IsEqual(1200f / 1330f);
    }

    [TestCase]
    public void The_hull_and_a_part_with_one_option_have_no_arrows()
    {
        var window = AddWindow();
        var ship = BuildShip();

        ship.EnginePartIds = [150];
        window.Open(new ShipBuildDraft(BuildStart(), ship));

        AssertThat(PartRow(window, ShipBuildSlot.Hull).NextButton.Disabled).IsTrue();
        AssertThat(PartRow(window, ShipBuildSlot.Engine).PreviousButton.Disabled).IsTrue();
        AssertThat(PartRow(window, ShipBuildSlot.Bow).NextButton.Disabled).IsFalse();
    }

    [TestCase]
    public void A_part_arrow_asks_for_the_previous_or_the_next_option_of_that_part()
    {
        var window = AddWindow();
        var steps = new List<PartStep>();

        window.PartStepRequested += (slot, direction) => steps.Add(new PartStep((ShipBuildSlot)slot, direction));
        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));

        PartRow(window, ShipBuildSlot.Bow).NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        PartRow(window, ShipBuildSlot.Cannon).PreviousButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(steps).ContainsExactly(new PartStep(ShipBuildSlot.Bow, 1), new PartStep(ShipBuildSlot.Cannon, -1));
    }

    [TestCase]
    public void A_change_shows_the_new_part_the_change_of_each_stat_and_the_change_of_the_cost()
    {
        var window = AddWindow();
        var draft = new ShipBuildDraft(BuildStart(), BuildShip());

        window.Open(draft);
        draft.Change(BuildBowChange());
        window.ShowChange(draft);

        AssertThat(PartRow(window, ShipBuildSlot.Bow).ValueLabel.Text).IsEqual("Medium Galley Bow");
        AssertThat(PartRow(window, ShipBuildSlot.Bow).ThemeTypeVariation).IsEqual(ShipBuildStyle.ToggledPartRow);
        AssertThat(PartRow(window, ShipBuildSlot.Cannon).ThemeTypeVariation).IsEqual(ShipBuildStyle.PartRow);
        AssertThat(StatRow(window, 4).ValueLabel.Text).IsEqual("1260");
        AssertThat(StatRow(window, 4).ChangeLabel.Text).IsEqual("+60");
        AssertThat(StatRow(window, 4).Bar.PreviousRatio).IsEqual(1200f / 1330f);
        AssertThat(StatRow(window, 0).ChangeLabel.Text).IsEmpty();
        AssertThat(window.CostLabel.Text).IsEqual("29,959");
        AssertThat(window.CostChangeLabel.Visible).IsTrue();
        AssertThat(window.CostChangeLabel.Text).IsEqual("+469");
        AssertThat(window.CostChangeLabel.ThemeTypeVariation).IsEqual(ShipBuildStyle.CostChange);
    }

    [TestCase]
    public void A_change_to_a_weaker_and_cheaper_part_shows_a_loss_and_a_saving()
    {
        var window = AddWindow();
        var draft = new ShipBuildDraft(BuildBowChange(), BuildShip());

        window.Open(draft);
        draft.Change(BuildStart());
        window.ShowChange(draft);

        AssertThat(StatRow(window, 4).ChangeLabel.Text).IsEqual("-60");
        AssertThat(StatRow(window, 4).ChangeLabel.ThemeTypeVariation).IsEqual(ShipBuildStyle.ErrorStatChange);
        AssertThat(window.CostChangeLabel.Text).IsEqual("-469");
        AssertThat(window.CostChangeLabel.ThemeTypeVariation).IsEqual(ShipBuildStyle.SuccessCostChange);
    }

    [TestCase]
    public void A_second_change_shows_all_the_changes_against_the_first_build()
    {
        var window = AddWindow();
        var draft = new ShipBuildDraft(BuildStart(), BuildShip());

        window.Open(draft);
        draft.Change(BuildBowChange());
        window.ShowChange(draft);
        draft.Change(BuildCannonChange());
        window.ShowChange(draft);

        AssertThat(PartRow(window, ShipBuildSlot.Bow).ThemeTypeVariation).IsEqual(ShipBuildStyle.ToggledPartRow);
        AssertThat(PartRow(window, ShipBuildSlot.Cannon).ThemeTypeVariation).IsEqual(ShipBuildStyle.ToggledPartRow);
        AssertThat(StatRow(window, 4).ChangeLabel.Text).IsEqual("+60");
        AssertThat(StatRow(window, 1).ChangeLabel.Text).IsEqual("+9");
        AssertThat(StatRow(window, 1).Bar.PreviousRatio).IsEqual(100f / 109f);
        AssertThat(window.CostChangeLabel.Text).IsEqual("+769");
    }

    [TestCase]
    public void A_build_set_back_to_its_first_parts_shows_no_change()
    {
        var window = AddWindow();
        var draft = new ShipBuildDraft(BuildStart(), BuildShip());

        window.Open(draft);
        draft.Change(BuildBowChange());
        window.ShowChange(draft);
        draft.Change(BuildStart());
        window.ShowChange(draft);

        AssertThat(PartRow(window, ShipBuildSlot.Bow).ThemeTypeVariation).IsEqual(ShipBuildStyle.PartRow);
        AssertThat(StatRows(window).All(row => row.ChangeLabel.Text.Length == 0)).IsTrue();
        AssertThat(window.CostChangeLabel.Visible).IsFalse();
    }

    [TestCase]
    public void Confirm_is_off_until_the_name_has_two_characters_and_sends_the_name()
    {
        var window = AddWindow();
        var names = new List<string>();

        window.BuildRequested += name => names.Add(name);
        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));

        AssertThat(window.ConfirmButton.Disabled).IsTrue();

        TypeName(window, "P");

        AssertThat(window.ConfirmButton.Disabled).IsTrue();

        TypeName(window, "Pearl");
        window.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.ConfirmButton.Disabled).IsFalse();
        AssertThat(names).ContainsExactly("Pearl");
        AssertThat(window.NameField.MaxLength).IsEqual(ShipBuildDraft.MaximumNameLength);
    }

    [TestCase]
    public void A_new_build_clears_the_name_of_the_build_before()
    {
        var window = AddWindow();

        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));
        TypeName(window, "Pearl");
        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));

        AssertThat(window.NameField.Text).IsEmpty();
        AssertThat(window.ConfirmButton.Disabled).IsTrue();
    }

    [TestCase]
    public void Cancel_and_the_close_button_close_the_window_and_report_the_cancel()
    {
        var window = AddWindow();
        var cancelCount = 0;

        window.Cancelled += () => cancelCount++;
        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));
        window.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.IsOpen).IsFalse();

        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));
        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.IsOpen).IsFalse();
        AssertThat(cancelCount).IsEqual(2);
    }

    [TestCase]
    public void A_close_after_the_build_reports_no_cancel()
    {
        var window = AddWindow();
        var cancelCount = 0;

        window.Cancelled += () => cancelCount++;
        window.Open(new ShipBuildDraft(BuildStart(), BuildShip()));
        window.Close();
        window.Cancel();

        AssertThat(window.IsOpen).IsFalse();
        AssertThat(cancelCount).IsEqual(0);
    }

    [TestCase]
    public void A_ship_that_is_not_in_the_ship_table_shows_no_ship_and_full_bars()
    {
        var window = AddWindow();

        window.Open(new ShipBuildDraft(BuildStart(), null));

        AssertThat(window.Portrait.Visible).IsFalse();
        AssertThat(StatRow(window, 0).Bar.Ratio).IsEqual(1f);
        AssertThat(PartRow(window, ShipBuildSlot.Engine).NextButton.Disabled).IsFalse();
    }

    private static void TypeName(ShipBuildWindow window, string name)
    {
        window.NameField.Text = name;
        window.NameField.EmitSignal(LineEdit.SignalName.TextChanged, name);
    }

    private static ShipBuildPartRow PartRow(ShipBuildWindow window, ShipBuildSlot slot)
    {
        return window.Parts.GetChild<ShipBuildPartRow>((int)slot);
    }

    private static ShipBuildStatRow StatRow(ShipBuildWindow window, int index)
    {
        return window.Stats.GetChild<ShipBuildStatRow>(index);
    }

    private static IEnumerable<ShipBuildStatRow> StatRows(ShipBuildWindow window)
    {
        return window.Stats.GetChildren().OfType<ShipBuildStatRow>();
    }

    private static List<string> ShownParts(ShipBuildWindow window)
    {
        return Enumerable.Range(0, 5).Select(slot => PartRow(window, (ShipBuildSlot)slot).ValueLabel.Text).ToList();
    }

    private static List<string> ShownStats(ShipBuildWindow window)
    {
        return StatRows(window).Select(row => row.ValueLabel.Text).ToList();
    }

    private static ShipBuild BuildStart()
    {
        return new ShipBuild("Swordfish", "Bio Swordfish Hull", new ShipBuildPart(0, "Light Battleship Bow"),
            new ShipBuildPart(0, "Bio Thrash 100"), new ShipBuildPart(0, "OSM Penetrating Cannon"),
            new ShipBuildPart(0, "Fishing Net"),
            new ShipBuildStats(29490, 202, 303, 4860, 450, 0, 88, 1200, 1, 100, 24));
    }

    private static ShipBuild BuildBowChange()
    {
        return BuildStart() with
        {
            Bow = new ShipBuildPart(1, "Medium Galley Bow"),
            Stats = BuildStart().Stats with { Cost = 29959, Fuel = 1260 },
        };
    }

    private static ShipBuild BuildCannonChange()
    {
        return BuildBowChange() with
        {
            Cannon = new ShipBuildPart(1, "OSM Rapid Cannon"),
            Stats = BuildBowChange().Stats with { Cost = 30259, FiringSpeed = 109 },
        };
    }

    private static ShipEntry BuildShip()
    {
        return new ShipEntry
        {
            Id = 6, Name = "Swordfish", CharacterId = 310, HullPartId = 48, BowPartIds = [130, 131, 132],
            EnginePartIds = [150, 151], CannonPartIds = [161, 162, 163], ComponentPartIds = [73, 74],
            MaximumStats = new ShipStats
            {
                Attack = 341, FiringSpeed = 109, Durability = 4860, Defense = 88, Fuel = 1330, FuelUsage = 1,
                Speed = 460, Capacity = 24,
            },
        };
    }

    private static ShipBuildWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<ShipBuildWindow>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(new CharacterTable([]), null!, new RigTable([]), new ShipTable([]), new ShipPartTable([]),
            new Localizer("en"));
        window.Hide();

        return AutoFree(window)!;
    }

    private record PartStep(ShipBuildSlot Slot, int Direction);
}
