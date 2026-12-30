using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Buttons;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public partial class VersionButton : CaptionButton
{
    public override void _Ready()
    {
        Caption.MinimumSizeChanged += FitCaption;
        Caption.Text = "v" + ProjectSettings.GetSetting("application/config/version").AsString();

        FitCaption();
    }

    // The screens of the main menu take an accept key that a control leaves unhandled, so the button must take it.
    public override void _GuiInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed(InputActionName.Accept))
        {
            return;
        }

        AcceptEvent();

        EmitSignal(BaseButton.SignalName.Pressed);
    }

    private void FitCaption()
    {
        CustomMinimumSize = new Vector2(Caption.GetCombinedMinimumSize().X, CustomMinimumSize.Y);
    }
}
