using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Respawn;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Respawn;

[TestSuite]
[RequireGodotRuntime]
public class DeathWindowTests
{
    private const string WindowPath = "res://Features/Respawn/DeathWindow.tscn";

    private const string MapName = "garner";

    [TestCase]
    public void A_sunk_ship_shows_the_ship_sunk_title_the_spawn_text_and_the_salvage_notice()
    {
        var window = AddWindow();
        var prompt = new DeathPrompt();

        prompt.Die(MapName, isOnShip: true);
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

        prompt.Die(MapName, isOnShip: false);
        window.ShowPrompt(prompt);

        AssertThat(window.Frame.TitleLabel.Text).IsEqual("Revive");
        AssertThat(window.MessageLabel.Text).IsEqual("Revive in town?");
        AssertThat(window.Notice.Visible).IsFalse();
        AssertThat(window.TownButton.Text).IsEqual("Revive in town");
    }

    [TestCase]
    public async Task The_window_opens_above_the_center_of_the_screen()
    {
        var window = AddWindow();

        await Open(window, new DeathPrompt(), isOnShip: false);

        var center = window.Frame.Position + (window.Frame.Size / 2f);

        AssertThat(center.DistanceTo((window.Size / 2f) + new Vector2(0, -80))).IsLess(1f);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_drag_of_the_title_bar_moves_the_window(bool isOnShip)
    {
        var window = AddWindow();

        await Open(window, new DeathPrompt(), isOnShip);

        var openedPosition = window.Frame.Position;

        Drag(window.Frame, new Vector2(-40, 30));

        AssertThat(window.Frame.Position).IsEqual(openedPosition + new Vector2(-40, 30));
    }

    [TestCase]
    public async Task A_drag_past_the_screen_edge_keeps_the_window_inside_the_screen()
    {
        var window = AddWindow();

        await Open(window, new DeathPrompt(), isOnShip: false);

        Drag(window.Frame, new Vector2(-10000, -10000));

        AssertThat(window.Frame.Position).IsEqual(Vector2.Zero);

        Drag(window.Frame, new Vector2(20000, 20000));

        AssertThat(window.Frame.Position).IsEqual(window.Size - window.Frame.Size);
    }

    [TestCase]
    public async Task An_update_of_the_open_window_does_not_move_it_back()
    {
        var window = AddWindow();
        var prompt = new DeathPrompt();

        await Open(window, prompt, isOnShip: false);
        Drag(window.Frame, new Vector2(-40, 30));

        var movedPosition = window.Frame.Position;

        prompt.ReturnToTown();
        window.ShowPrompt(prompt);
        await ISceneRunner.SyncProcessFrame;

        AssertThat(window.Frame.Position).IsEqual(movedPosition);
    }

    [TestCase]
    public async Task The_next_death_opens_the_moved_window_in_the_center_again()
    {
        var window = AddWindow();
        var prompt = new DeathPrompt();

        await Open(window, prompt, isOnShip: false);

        var openedPosition = window.Frame.Position;

        Drag(window.Frame, new Vector2(-40, 30));
        prompt.Respawn();
        window.ShowPrompt(prompt);
        await Open(window, prompt, isOnShip: false);

        AssertThat(window.Frame.Position).IsEqual(openedPosition);
    }

    [TestCase]
    public async Task The_revive_offer_moves_by_its_title_bar_while_the_death_window_is_open()
    {
        var window = AddWindow();
        var prompt = new DeathPrompt();

        await Open(window, prompt, isOnShip: false);
        prompt.ReceiveOffer("Accept?", RespawnChoice.InPlace);
        window.ShowPrompt(prompt);
        await ISceneRunner.SyncProcessFrame;

        var openedPosition = window.ReviveOfferPopup.Position;
        var deathWindowPosition = window.Frame.Position;

        Drag(window.ReviveOfferPopup.Frame, new Vector2(-40, 30));

        AssertThat(window.ReviveOfferPopup.Position).IsEqual(openedPosition + new Vector2I(-40, 30));
        AssertThat(window.Frame.Position).IsEqual(deathWindowPosition);
    }

    private static async Task Open(DeathWindow window, DeathPrompt prompt, bool isOnShip)
    {
        prompt.Die(MapName, isOnShip);
        window.ShowPrompt(prompt);

        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;
    }

    private static void Drag(WindowFrame frame, Vector2 relative)
    {
        Send(frame, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Send(frame, new InputEventMouseMotion { Relative = relative });
        Send(frame, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false });
    }

    private static void Send(WindowFrame frame, InputEvent inputEvent)
    {
        frame.TitleBar.EmitSignal(Control.SignalName.GuiInput, inputEvent);
    }

    private static DeathWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<DeathWindow>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Setup(new Localizer("en"));

        return AutoFree(window)!;
    }
}
