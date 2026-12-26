using System;
using System.Globalization;
using Godot;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.SkillStates;

public partial class StateIcon : Panel
{
    private const float HoverBrightness = 1.2f;

    private const int NoShownSeconds = int.MinValue;

    private static readonly Color HoveredModulate = new(HoverBrightness, HoverBrightness, HoverBrightness);

    private TextureCache _textureCache = null!;

    private Localizer? _localizer;

    private string? _iconPath;

    private float _fill = -1f;

    private int? _shownSeconds = NoShownSeconds;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public Control Fill { get; set; } = null!;

    [Export] public Panel Border { get; set; } = null!;

    [Export] public Control HoverBorder { get; set; } = null!;

    [Export] public Control? TimePlate { get; set; }

    [Export] public Label? TimeLabel { get; set; }

    [Export] public Control? LevelPlate { get; set; }

    [Export] public Label? LevelLabel { get; set; }

    public SkillState State { get; private set; } = null!;

    public override void _Ready()
    {
        MouseEntered += () => SetHovered(true);
        MouseExited += () => SetHovered(false);
    }

    public void Setup(TextureCache textureCache, Localizer? localizer)
    {
        _textureCache = textureCache;
        _localizer = localizer;
    }

    public void SetState(SkillState state, DateTime now)
    {
        State = state;
        Border.ThemeTypeVariation = state.Entry.IsHarmful ? StateIconStyle.HarmfulBorder : StateIconStyle.Border;

        if (LevelPlate != null && LevelLabel != null)
        {
            LevelPlate.Visible = state.Level > 1;
            LevelLabel.Text = state.Level.ToString(CultureInfo.InvariantCulture);
        }

        _shownSeconds = NoShownSeconds;
        UpdateTime(now);
        UpdateIcon(state.IconPath);
    }

    public void UpdateTime(DateTime now)
    {
        var fill = State.MeasureFill(now);

        if (fill != _fill)
        {
            _fill = fill;
            Fill.AnchorBottom = fill;
            Fill.Visible = fill > 0f;
        }

        if (TimePlate == null || TimeLabel == null || _localizer == null)
        {
            return;
        }

        var left = State.MeasureTimeLeft(now);
        int? seconds = left is { } timeLeft ? (int)timeLeft.TotalSeconds : null;

        if (seconds == _shownSeconds)
        {
            return;
        }

        _shownSeconds = seconds;
        TimeLabel.Text = left is { } shown ? _localizer.Text(StateTime.SelectIconText(shown)) : string.Empty;
        TimePlate.Visible = left != null;
    }

    private void SetHovered(bool isHovered)
    {
        Icon.Modulate = isHovered ? HoveredModulate : Colors.White;
        HoverBorder.Visible = isHovered;
    }

    private async void UpdateIcon(string? iconPath)
    {
        if (iconPath == _iconPath)
        {
            return;
        }

        _iconPath = iconPath;
        Visible = false;

        if (iconPath == null)
        {
            return;
        }

        var texture = await _textureCache.Read(iconPath);

        if (iconPath != _iconPath || !IsInstanceValid(this))
        {
            return;
        }

        Icon.Texture = texture;
        Visible = texture != null;
    }
}
