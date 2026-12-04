using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.UI.Buttons;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Hud;

public partial class WindowBar : HBoxContainer
{
    private readonly Dictionary<StringName, ActionButton> _windowButtonsByAction = [];

    [Signal] public delegate void WindowToggleRequestedEventHandler(StringName action);

    [Signal] public delegate void GameMenuRequestedEventHandler();

    [Export] public ActionButton GameMenuButton { get; set; } = null!;

    public void Setup(Localizer localizer, ActionKeyText actionKeyText)
    {
        foreach (var button in GetChildren().OfType<ActionButton>())
        {
            button.Setup(localizer, actionKeyText);
        }
    }

    public override void _Ready()
    {
        // TODO: show GuildButton, HelpButton and FriendButton when the client has their windows.
        // TODO: play the button click sound (sound 26) on each click when the client has audio.
        GameMenuButton.Pressed += () => EmitSignal(SignalName.GameMenuRequested);

        foreach (var button in GetChildren().OfType<ActionButton>().Where(button => button != GameMenuButton))
        {
            _windowButtonsByAction.Add(button.InputAction, button);
            button.Toggled += isPressed => RequestWindowToggle(button, isPressed);
        }
    }

    public void SetActionPressed(StringName action, bool isPressed)
    {
        if (_windowButtonsByAction.TryGetValue(action, out var button))
        {
            button.SetPressedNoSignal(isPressed);
        }
    }

    private void RequestWindowToggle(ActionButton button, bool isPressed)
    {
        button.SetPressedNoSignal(!isPressed);

        EmitSignal(SignalName.WindowToggleRequested, button.InputAction);
    }
}
