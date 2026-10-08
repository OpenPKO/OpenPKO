using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.UI;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class ProjectThemeTests
{
    private const string ThemedType = "ListActionRow";

    private const string ThemedColorName = "dash_color";

    private static readonly Color ThemedColor = new Color(1, 1, 1, 0.4f);

    [TestCase]
    public async Task Control_under_canvas_layer_resolves_applied_theme()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var selected = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);

        ProjectTheme.Apply(selected);

        var layer = AutoFree(new CanvasLayer())!;
        var control = new Control();

        layer.AddChild(control);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(layer);

        AssertThat(control.GetThemeColor(ThemedColorName, ThemedType)).IsEqual(ThemedColor);
        AssertThat(control.GetThemeDefaultFont()).IsEqual(selected.DefaultFont);
        AssertThat(control.GetThemeDefaultFontSize()).IsEqual(selected.DefaultFontSize);
    }
}
