using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.UI.Popups;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI.Popups;

[TestSuite]
[RequireGodotRuntime]
public class ConfirmPopupTests
{
    [TestCase]
    public void A_confirm_popup_and_a_quantity_popup_do_not_dim_the_screen()
    {
        var confirm = AddPopup<ConfirmPopup>("res://UI/Popups/ConfirmPopup.tscn");
        var quantity = AddPopup<QuantityPopup>("res://UI/Popups/QuantityPopup.tscn");

        confirm.Open("Delete item", "Delete Apple?", "Delete", true);
        quantity.Open("Throw item", "Throw how many Apple?", "Throw", 4, 4, true);

        AssertThat(confirm.GetNode<CanvasItem>("Scrim").Visible).IsFalse();
        AssertThat(quantity.GetNode<CanvasItem>("Scrim").Visible).IsFalse();
    }

    [TestCase]
    public async Task A_confirm_popup_moves_with_its_title_bar_and_opens_in_the_center_again()
    {
        var popup = AddPopup<ConfirmPopup>("res://UI/Popups/ConfirmPopup.tscn");
        var titleBar = popup.Frame.TitleBar;

        popup.Open("Delete item", "Delete Apple?", "Delete", true);
        await Settle();

        var center = popup.Position;

        Send(titleBar, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Send(titleBar, new InputEventMouseMotion { Relative = new Vector2(-40, 30) });
        Send(titleBar, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false });

        AssertThat(popup.Position).IsEqual(center + new Vector2I(-40, 30));

        popup.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);
        popup.Open("Delete item", "Delete Apple?", "Delete", true);
        await Settle();

        AssertThat(popup.Position).IsEqual(center);
    }

    [TestCase]
    public async Task A_confirm_popup_is_as_large_as_its_frame_and_its_shadow()
    {
        var popup = AddPopup<ConfirmPopup>("res://UI/Popups/ConfirmPopup.tscn");

        popup.Open("Delete item", "Delete Apple?", "Delete", true);
        await Settle();

        AssertThat(popup.Exclusive).IsFalse();
        AssertThat(popup.Size.X).IsLess((int)popup.Frame.Size.X + 64);
        AssertThat(popup.Size.Y).IsLess((int)popup.Frame.Size.Y + 64);
    }

    private static T AddPopup<T>(string path) where T : PopupBase
    {
        var popup = AutoFree(GD.Load<PackedScene>(path).Instantiate<T>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(popup);

        return popup;
    }

    private static void Send(Control control, InputEvent received)
    {
        control.EmitSignal(Control.SignalName.GuiInput, received);
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < 3; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }
}
