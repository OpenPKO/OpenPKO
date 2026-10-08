using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.UI.Buttons;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI.Buttons;

[TestSuite]
[RequireGodotRuntime]
public class SceneMenuItemTests
{
    private const string ScenePath = "res://UI/Buttons/SceneMenuItem.tscn";

    [TestCase]
    public async Task A_menu_item_shows_the_accent_diamond_with_a_glow()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var item = AddItem(ThemeLibrary.Compose(loaded!, StyleCatalog.Builders));
        var diamond = (StyleBoxFlat)item.Diamond.GetThemeStylebox("panel");

        AssertThat(diamond.BgColor).IsEqual(loaded!.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(diamond.ShadowSize).IsGreater(0);
    }

    [TestCase]
    public async Task A_destructive_menu_item_shows_the_destructive_diamond_with_no_glow()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var item = AddItem(ThemeLibrary.Compose(loaded!, StyleCatalog.Builders));

        item.ThemeTypeVariation = SceneMenuItemStyle.DestructiveItem;

        var diamond = (StyleBoxFlat)item.Diamond.GetThemeStylebox("panel");

        AssertThat(diamond.BgColor).IsEqual(loaded!.Theme.Get(ThemeRegistry.SceneDestructiveText));
        AssertThat(diamond.ShadowSize).IsEqual(0);
    }

    private static SceneMenuItem AddItem(Theme theme)
    {
        var item = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<SceneMenuItem>())!;

        item.Theme = theme;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(item);

        return item;
    }
}
