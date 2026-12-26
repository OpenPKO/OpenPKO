using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Inventory;

[TestSuite]
[RequireGodotRuntime]
public class ItemCellTests
{
    private const string ScenePath = "res://Features/Inventory/ItemCell.tscn";

    [TestCase]
    public void A_cell_in_every_state_adds_no_theme_override_other_than_spacing()
    {
        var cell = CreateCell();
        var sceneOverrides = ThemeOverrides.BelowExceptSpacing(cell);

        cell.ShowItem(null, 0, false);
        cell.SetMark(9, null);
        cell.SetDragged(true);
        cell.SetFaded(true);
        cell.ShowCooldown(0.5f);
        cell.ShowDropRing(true);
        cell.SetBlocked(true);
        cell.SetLocked(true);

        var added = ThemeOverrides.BelowExceptSpacing(cell).Except(sceneOverrides).ToList();

        AssertThat(added).OverrideFailureMessage($"The cell adds {string.Join(", ", added)}").IsEmpty();
    }

    [TestCase]
    public void A_dragged_item_and_a_faded_cell_take_the_faded_tint_of_the_theme()
    {
        var cell = CreateCell();
        var faded = TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.ItemCellTintFaded);

        cell.SetDragged(true);
        cell.SetFaded(true);

        AssertThat(cell.Icon.Modulate).IsEqual(faded);
        AssertThat(cell.Modulate).IsEqual(faded);
    }

    private static ItemCell CreateCell()
    {
        var cell = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ItemCell>())!;

        cell.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(cell);

        return cell;
    }
}
