using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Hud;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class HudScreenTests
{
    private const string HudPath = "res://Features/Hud/HudScreen.tscn";

    private const string InventoryAction = "inventory";

    [TestCase]
    public void Two_windows_with_the_same_toggle_action_log_an_error_and_only_the_first_one_toggles()
    {
        using var log = new CaptureLog();
        var hud = GD.Load<PackedScene>(HudPath).Instantiate<HudScreen>();
        hud.MapWindow.ToggleAction = InventoryAction;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(hud);
        AutoFree(hud);

        hud.ToggleWindow(InventoryAction);

        AssertThat(log.Errors)
            .Contains("MapWindow is not linked to inventory: InventoryWindow has the same toggle action");
        AssertThat(hud.InventoryWindow.Visible).IsTrue();
        AssertThat(hud.MapWindow.Visible).IsFalse();
    }
}
