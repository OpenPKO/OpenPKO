using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.MainMenu.Menu;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.MainMenu.Menu;

[TestSuite]
[RequireGodotRuntime]
public class ContinueButtonTests
{
    private const string ScenePath = "res://Features/MainMenu/Menu/ContinueButton.tscn";

    [TestCase]
    public void The_button_shows_the_account_and_the_server_of_the_last_login()
    {
        var button = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ContinueButton>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(button);
        button.SetLogin("godot", "Argent");

        AssertThat(button.Detail.Text).IsEqual("godot · Argent");
    }

    [TestCase]
    public async Task The_button_is_as_wide_as_its_content()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var button = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ContinueButton>())!;

        tree.Root.AddChild(button);
        button.SetLogin("a long account name", "a long server name");

        await button.ToSignal(button.Layout, Control.SignalName.MinimumSizeChanged);

        AssertThat(button.CustomMinimumSize.X).IsEqual(button.Layout.GetCombinedMinimumSize().X);
    }
}
