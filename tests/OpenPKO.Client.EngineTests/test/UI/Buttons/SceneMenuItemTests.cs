using GdUnit4;
using Godot;
using OpenPKO.Client.UI.Buttons;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI.Buttons;

[TestSuite]
[RequireGodotRuntime]
public class SceneMenuItemTests
{
    private const string ScenePath = "res://UI/Buttons/SceneMenuItem.tscn";

    [TestCase]
    public void A_destructive_menu_item_shows_the_destructive_diamond_with_no_glow()
    {
        var loaded = TestTheme.LoadedNavy;
        var item = AddItem();
        var accentDiamond = (StyleBoxFlat)item.Diamond.GetThemeStylebox("panel");

        AssertThat(accentDiamond.BgColor).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(accentDiamond.ShadowSize).IsGreater(0);

        item.ThemeTypeVariation = SceneMenuItemStyle.DestructiveItem;

        var diamond = (StyleBoxFlat)item.Diamond.GetThemeStylebox("panel");

        AssertThat(diamond.BgColor).IsEqual(loaded.Theme.Get(ThemeRegistry.SceneDestructiveText));
        AssertThat(diamond.ShadowSize).IsEqual(0);
    }

    private static SceneMenuItem AddItem()
    {
        var item = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<SceneMenuItem>())!;

        item.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(item);

        return item;
    }
}
