using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Inventory;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Inventory;

[TestSuite]
[RequireGodotRuntime]
public class ItemCellTests
{
    private const string ScenePath = "res://Features/Inventory/ItemCell.tscn";

    [TestCase]
    public async Task A_cell_in_every_state_adds_no_theme_override_other_than_spacing()
    {
        var cell = CreateCell(await LoadNavy());
        var sceneOverrides = ThemeOverrides.BelowExceptSpacing(cell);

        cell.ShowItem(null, 0, false);
        cell.ShowMark(9, null);
        cell.ShowDragged(true);
        cell.ShowFaded(true);
        cell.ShowCooldown(0.5f);
        cell.ShowDropRing(true);
        cell.SetBlocked(true);
        cell.SetLocked(true);

        var added = ThemeOverrides.BelowExceptSpacing(cell).Except(sceneOverrides).ToList();

        AssertThat(added).OverrideFailureMessage($"The cell adds {string.Join(", ", added)}").IsEmpty();
    }

    [TestCase]
    public async Task A_dragged_item_and_a_faded_cell_take_the_faded_tint_of_the_theme()
    {
        var loaded = await LoadNavy();
        var cell = CreateCell(loaded);
        var faded = loaded.Theme.Get(ThemeRegistry.ItemCellTintFaded);

        cell.ShowDragged(true);
        cell.ShowFaded(true);

        AssertThat(cell.Icon.Modulate).IsEqual(faded);
        AssertThat(cell.Modulate).IsEqual(faded);
    }

    private static async Task<LoadedTheme> LoadNavy()
    {
        return (await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId))!;
    }

    private static ItemCell CreateCell(LoadedTheme loaded)
    {
        var cell = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ItemCell>())!;

        cell.Theme = ThemeLibrary.Compose(loaded, StyleCatalog.Builders);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(cell);

        return cell;
    }
}
