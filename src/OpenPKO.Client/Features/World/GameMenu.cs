using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Buttons;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.World;

public partial class GameMenu : Screen
{
    private const double FadeSeconds = 0.15;

    private Choice _choice;

    private Localizer _localizer = null!;

    private Tween? _fade;

    [Signal]
    public delegate void SettingsRequestedEventHandler();

    [Signal]
    public delegate void SwitchCharacterConfirmedEventHandler();

    [Signal]
    public delegate void LogOutConfirmedEventHandler();

    [Signal]
    public delegate void ExitConfirmedEventHandler();

    [Export] public ActionArea ActionArea { get; set; } = null!;

    [Export] public Control Items { get; set; } = null!;

    [Export] public SceneMenuItem SettingsItem { get; set; } = null!;

    [Export] public SceneMenuItem SwitchCharacterItem { get; set; } = null!;

    [Export] public SceneMenuItem LogOutItem { get; set; } = null!;

    [Export] public SceneMenuItem ExitItem { get; set; } = null!;

    [Export] public InlineConfirmation Confirmation { get; set; } = null!;

    [Export] public Label ConfirmTitle { get; set; } = null!;

    public bool IsOpen { get; private set; }

    public bool IsLocked { get; private set; }

    public bool IsConfirming => Confirmation.IsOpen;

    protected override Control? NavigationStart => CanChoose ? SettingsItem : null;

    private bool CanChoose => IsOpen && !IsLocked && !IsConfirming;

    private SceneMenuItem ChoiceItem => _choice switch
    {
        Choice.SwitchCharacter => SwitchCharacterItem,
        Choice.LogOut => LogOutItem,
        _ => ExitItem,
    };

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void _Ready()
    {
        SettingsItem.Pressed += RequestSettings;
        SwitchCharacterItem.Pressed += () => Ask(Choice.SwitchCharacter);
        LogOutItem.Pressed += () => Ask(Choice.LogOut);
        ExitItem.Pressed += () => Ask(Choice.Exit);
        Confirmation.Confirmed += ConfirmChoice;
        Confirmation.Cancelled += ShowItems;

        StackFocus(SettingsItem, SwitchCharacterItem, LogOutItem, ExitItem);

        Hide();
    }

    public void Open()
    {
        if (IsOpen || IsLocked)
        {
            return;
        }

        IsOpen = true;

        GetViewport().GuiReleaseFocus();

        Confirmation.Close();
        Confirmation.Hide();
        Items.Show();
        Items.Modulate = Colors.White;

        if (!Visible)
        {
            Modulate = Colors.Transparent;

            Show();
        }

        FadeTo(1f);
    }

    public void Dismiss()
    {
        if (!IsOpen || IsLocked)
        {
            return;
        }

        FadeOut();
    }

    public void CancelConfirm()
    {
        if (!IsLocked)
        {
            Confirmation.Cancel();
        }
    }

    private void RequestSettings()
    {
        if (!CanChoose)
        {
            return;
        }

        FadeOut();
        EmitSignal(SignalName.SettingsRequested);
    }

    private void Ask(Choice choice)
    {
        if (!CanChoose)
        {
            return;
        }

        _choice = choice;

        var model = choice switch
        {
            Choice.SwitchCharacter => new ConfirmPromptModel("world.game-menu.switch-character",
                "world.game-menu.switch-question", "world.game-menu.switch-accept", ButtonStyle.Primary),
            Choice.LogOut => new ConfirmPromptModel("world.game-menu.log-out", "world.game-menu.log-out-question",
                "world.game-menu.log-out", ButtonStyle.Primary),
            _ => new ConfirmPromptModel("world.game-menu.exit-game", "world.game-menu.exit-question",
                "world.game-menu.exit", ButtonStyle.Destructive),
        };

        _localizer.Bind(ConfirmTitle, Label.PropertyName.Text, model.TitleKey);
        _localizer.Bind(Confirmation.ConfirmButton, Button.PropertyName.Text, model.AcceptKey);
        Confirmation.ConfirmButton.ThemeTypeVariation = model.AcceptStyle;

        ActionArea.Switch(Confirmation);

        Confirmation.Open(_localizer, model.QuestionKey);
    }

    private void ShowItems()
    {
        ActionArea.Switch(Items);

        if (Confirmation.WasOpenedWithKeyboard)
        {
            ChoiceItem.GrabFocus();
        }
    }

    private void ConfirmChoice()
    {
        IsLocked = true;

        switch (_choice)
        {
            case Choice.SwitchCharacter:
                FadeOut();
                EmitSignal(SignalName.SwitchCharacterConfirmed);
                break;
            case Choice.LogOut:
                EmitSignal(SignalName.LogOutConfirmed);
                break;
            default:
                EmitSignal(SignalName.ExitConfirmed);
                break;
        }
    }

    private void FadeOut()
    {
        IsOpen = false;

        GetViewport().GuiReleaseFocus();

        FadeTo(0f).Chain().TweenCallback(Callable.From(Hide));
    }

    private Tween FadeTo(float alpha)
    {
        _fade?.Kill();
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", alpha, FadeSeconds);

        return _fade;
    }

    private record ConfirmPromptModel(string TitleKey, string QuestionKey, string AcceptKey, StringName AcceptStyle);

    private enum Choice
    {
        SwitchCharacter,
        LogOut,
        Exit,
    }
}
