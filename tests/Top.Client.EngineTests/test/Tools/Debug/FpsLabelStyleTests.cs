using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Hud;
using Top.Client.Tools.Debug.Performance;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Tools.Debug;

[TestSuite]
[RequireGodotRuntime]
public class FpsLabelStyleTests
{
    [TestCase]
    public async Task The_fps_label_derives_from_the_world_hud_text_and_adds_an_outline()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var label = AutoFree(new Label { Theme = theme, ThemeTypeVariation = FpsLabelStyle.Label })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(label);

        AssertThat(theme.GetTypeVariationBase(FpsLabelStyle.Label)).IsEqual(HudTextStyle.World);
        AssertThat(label.GetThemeColor("font_color")).IsEqual(loaded!.Theme.Get(ThemeRegistry.HudText));
        AssertThat(label.GetThemeColor("font_outline_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.DebugFpsOutline));
        AssertThat(label.GetThemeConstant("outline_size")).IsGreater(0);
    }
}
