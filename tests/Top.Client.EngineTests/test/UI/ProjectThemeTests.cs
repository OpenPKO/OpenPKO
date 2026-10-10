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

    [TestCase]
    public async Task A_switch_keeps_a_window_that_has_no_set_size_at_its_minimum_size()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var tree = (SceneTree)Engine.GetMainLoop();
        var screen = AutoFree(new Control())!;
        var frame = new PanelContainer { ThemeTypeVariation = WindowStyle.Frame };
        var body = new MarginContainer { ThemeTypeVariation = BaseControlStyle.Inset16 };

        ProjectTheme.Apply(ThemeLibrary.Compose(loaded!, StyleCatalog.Builders));

        body.AddChild(new Label { Text = "Inventory" });
        frame.AddChild(body);
        frame.Position = new Vector2(100, 100);
        screen.AddChild(frame);
        tree.Root.AddChild(screen);

        await WaitFrames(tree, 3);

        var size = frame.Size;

        ProjectTheme.Apply(ThemeLibrary.Compose(loaded!, StyleCatalog.Builders));

        await WaitFrames(tree, 3);

        AssertThat(size).IsEqual(frame.GetCombinedMinimumSize());
        AssertThat(frame.Size).IsEqual(size);
    }

    [TestCase]
    public async Task A_switch_removes_an_item_that_the_selected_theme_does_not_have()
    {
        var old = new Theme();
        var selected = new Theme();

        old.SetColor(ThemedColorName, ThemedType, ThemedColor);
        selected.SetColor("font_color", ThemedType, ThemedColor);

        ProjectTheme.Apply(old);
        ProjectTheme.Apply(selected);

        var project = ThemeDB.GetProjectTheme();

        AssertThat(project.HasColor(ThemedColorName, ThemedType)).IsFalse();
        AssertThat(project.HasColor("font_color", ThemedType)).IsTrue();

        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);

        ProjectTheme.Apply(ThemeLibrary.Compose(loaded!, StyleCatalog.Builders));
    }

    private static async Task WaitFrames(SceneTree tree, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
