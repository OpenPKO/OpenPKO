using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Lobby.Select.Widgets;

public partial class StandNameplate : PanelContainer
{
    private const double LookSeconds = 0.3;

    private const float FadedTextAlpha = 0.3f;

    private static readonly StringName PanelStyle = "panel";

    private StyleBoxFlat _style = new StyleBoxFlat();

    private StyleBoxFlat? _normalStyle;

    private StyleBoxFlat? _selectedStyle;

    private StyleBoxFlat? _fadedStyle;

    private Localizer _localizer = null!;

    private bool _isSelected;

    private bool _isFaded;

    private bool _isApplyingTheme;

    private Tween? _look;

    [Signal]
    public delegate void ClickedEventHandler(bool isDoubleClick);

    [Export] public Control Lines { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label MetaLabel { get; set; } = null!;

    [Export] public Control Diamond { get; set; } = null!;

    public override void _Ready()
    {
        Diamond.Modulate = Colors.Transparent;

        ApplyTheme();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && !_isApplyingTheme)
        {
            ApplyTheme();
        }
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            return;
        }

        AcceptEvent();

        EmitSignal(SignalName.Clicked, click.DoubleClick);
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void ShowCharacter(string name, int level, string job)
    {
        NameLabel.Text = name;

        _localizer.Bind(MetaLabel, Label.PropertyName.Text, "lobby.nameplate.meta",
            () => new Dictionary<string, object> { ["level"] = level, ["job"] = job });

        Visible = true;

        ResetSize();
    }

    public void ShowSelected(bool isSelected)
    {
        _isSelected = isSelected;

        ShowLook();
    }

    public void ShowFaded(bool isFaded)
    {
        _isFaded = isFaded;

        ShowLook();
    }

    private void ApplyTheme()
    {
        _isApplyingTheme = true;

        RemoveThemeStyleboxOverride(PanelStyle);

        _normalStyle = GetThemeStylebox(PanelStyle) as StyleBoxFlat;
        _selectedStyle = GetThemeStylebox(PanelStyle, StandNameplateStyle.SelectedPlate) as StyleBoxFlat;
        _fadedStyle = GetThemeStylebox(PanelStyle, StandNameplateStyle.FadedPlate) as StyleBoxFlat;
        var shown = _look?.IsRunning() == true ? _style : FindLookStyle();

        _style = _normalStyle?.Duplicate() as StyleBoxFlat ?? new StyleBoxFlat();

        if (shown != null)
        {
            _style.BgColor = shown.BgColor;
            _style.BorderColor = shown.BorderColor;
        }

        AddThemeStyleboxOverride(PanelStyle, _style);

        _isApplyingTheme = false;

        if (_look?.IsRunning() == true)
        {
            ShowLook();
        }
    }

    private StyleBoxFlat? FindLookStyle()
    {
        return _isFaded ? _fadedStyle : _isSelected ? _selectedStyle : _normalStyle;
    }

    private void ShowLook()
    {
        if (FindLookStyle() is not { } target)
        {
            return;
        }

        _look?.Kill();
        _look = CreateTween().SetParallel();

        _look.TweenProperty(_style, "bg_color", target.BgColor, LookSeconds);
        _look.TweenProperty(_style, "border_color", target.BorderColor, LookSeconds);
        _look.TweenProperty(Diamond, "modulate:a", _isSelected && !_isFaded ? 1f : 0f, LookSeconds);
        _look.TweenProperty(Lines, "modulate:a", _isFaded ? FadedTextAlpha : 1f, LookSeconds);
    }
}
