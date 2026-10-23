using GdUnit4;
using Godot;
using Top.Client.Features.Respawn;
using Top.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Respawn;

[TestSuite]
[RequireGodotRuntime]
public class DeathWindowTests
{
    private const string WindowPath = "res://Features/Respawn/DeathWindow.tscn";

    private const string MapName = "garner";

    [TestCase]
    public void A_sunk_boat_shows_the_ship_sunk_title_the_spawn_text_and_the_salvage_notice()
    {
        var window = AddWindow();
        var prompt = new DeathPrompt();

        prompt.Die(MapName, isOnBoat: true);
        window.ShowPrompt(prompt);

        AssertThat(window.Frame.TitleLabel.Text).IsEqual("Ship sunk");
        AssertThat(window.MessageLabel.Text).IsEqual("You will be sent back to your spawn point.");
        AssertThat(window.Notice.Visible).IsTrue();
        AssertThat(window.NoticeLabel.Text).IsEqual("Salvage your ship at the Harbor Operator to sail again.");
        AssertThat(window.TownButton.Text).IsEqual("Return to spawn point");
    }

    [TestCase]
    public void A_death_on_land_shows_the_revive_title_and_no_notice()
    {
        var window = AddWindow();
        var prompt = new DeathPrompt();

        prompt.Die(MapName, isOnBoat: false);
        window.ShowPrompt(prompt);

        AssertThat(window.Frame.TitleLabel.Text).IsEqual("Revive");
        AssertThat(window.MessageLabel.Text).IsEqual("Revive in town?");
        AssertThat(window.Notice.Visible).IsFalse();
        AssertThat(window.TownButton.Text).IsEqual("Revive in town");
    }

    private static DeathWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<DeathWindow>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Setup(new Localizer("en"));

        return AutoFree(window)!;
    }
}
