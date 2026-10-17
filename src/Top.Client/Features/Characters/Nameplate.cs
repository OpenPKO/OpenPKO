using System.Collections.Generic;
using Godot;
using Top.Client.UI.Localization;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Characters;

public partial class Nameplate : Control
{
    private const int MonsterLevelGate = 10;

    private const float HalfHealth = 0.5f;

    private static readonly StringName FontColorName = "font_color";

    private Localizer _localizer = null!;

    private Node3D _target = null!;

    private Vector3 _headOffset;

    private CharacterState _character = null!;

    private NameplateRule _rule;

    private float _healthFraction;

    private bool _isBodyShown;

    // Copies of Visible and ZIndex skip an engine call in each frame where they do not change.
    private bool _isOnScreen;

    private int _zIndex;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label GuildLabel { get; set; } = null!;

    [Export] public Label HealthLabel { get; set; } = null!;

    [Export] public Control HealthBar { get; set; } = null!;

    [Export] public ColorRect HealthFill { get; set; } = null!;

    public bool HasParts { get; private set; }

    public bool IsBodyShown
    {
        get => _isBodyShown;
        set
        {
            _isBodyShown = value;

            Arrange();
        }
    }

    public Vector3 HeadPosition => _target.ToGlobal(_headOffset);

    public void Setup(Localizer localizer, Node3D target, float height, CharacterState character,
        NameplateRule rule)
    {
        _localizer = localizer;
        _target = target;
        _headOffset = Vector3.Up * height;
        _rule = rule;

        ChangeCharacter(character);
    }

    public override void _EnterTree()
    {
        _localizer.LanguageChanged += ShowTexts;
    }

    public override void _ExitTree()
    {
        _localizer.LanguageChanged -= ShowTexts;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            ShowHealthColor();
        }
    }

    public void ChangeCharacter(CharacterState character)
    {
        _character = character;

        // TODO: follow the player's level changes too; the monster level gate reads the player state of the setup or
        // of the last team leader change.
        ShowTexts();

        var maxHealth = Mathf.Max(character.MaxHealth, 0);
        var health = Mathf.Clamp(character.Health, 0, maxHealth);
        var barSize = HealthBar.CustomMinimumSize;
        _healthFraction = maxHealth > 0 ? (float)health / maxHealth : 0f;

        HealthLabel.Text = $"{health}/{maxHealth}";
        HealthFill.Size = new Vector2(barSize.X * _healthFraction, barSize.Y);
        ShowHealthColor();

        Arrange();
    }

    public void ChangeRule(NameplateRule rule)
    {
        var isPlayerChanged = !ReferenceEquals(rule.Player, _rule.Player);

        _rule = rule;

        if (isPlayerChanged)
        {
            ShowTexts();
        }

        Arrange();
    }

    public void MoveTo(Vector2 point, int zIndex)
    {
        Position = point;

        if (zIndex != _zIndex)
        {
            _zIndex = zIndex;
            ZIndex = zIndex;
        }

        ShowOnScreen(true);
    }

    public void HideOffScreen()
    {
        ShowOnScreen(false);
    }

    private void ShowOnScreen(bool isOnScreen)
    {
        if (isOnScreen == _isOnScreen)
        {
            return;
        }

        _isOnScreen = isOnScreen;
        Visible = isOnScreen;
    }

    private void ShowTexts()
    {
        NameLabel.Text = ToNameText(_character, _rule.Player.Level);
        GuildLabel.Text = ToGuildText(_character);
    }

    private string ToNameText(CharacterState character, int playerLevel)
    {
        if (character.ControlType != CharacterControlType.Monster)
        {
            return character.Name;
        }

        return character.Level - playerLevel <= MonsterLevelGate
            ? _localizer.Text("characters.nameplate.monster-level",
                new Dictionary<string, object> { ["level"] = character.Level, ["name"] = character.Name })
            : _localizer.Text("characters.nameplate.unknown-level",
                new Dictionary<string, object> { ["name"] = character.Name });
    }

    private string ToGuildText(CharacterState character)
    {
        if (character.GuildName.Length == 0)
        {
            return string.Empty;
        }

        // TODO: the retheme lane draws the guild leader flag, texture/ui/guildflag.tga, left of the guild line.
        return character.GuildMotto.Length > 0
            ? _localizer.Text("characters.nameplate.guild",
                new Dictionary<string, object> { ["name"] = character.GuildName, ["motto"] = character.GuildMotto })
            : character.GuildName;
    }

    private Color MeasureHealthColor()
    {
        var middle = GetThemeColor(NameplateStyle.MiddleName, NameplateStyle.Bar);

        return _healthFraction > HalfHealth
            ? middle.Lerp(GetThemeColor(NameplateStyle.HighName, NameplateStyle.Bar),
                (_healthFraction - HalfHealth) / HalfHealth)
            : GetThemeColor(NameplateStyle.LowName, NameplateStyle.Bar).Lerp(middle, _healthFraction / HalfHealth);
    }

    private void ShowHealthColor()
    {
        var color = MeasureHealthColor();

        HealthLabel.AddThemeColorOverride(FontColorName, color);
        HealthFill.Color = color;
    }

    private void Arrange()
    {
        var showsName = _rule.ShowsName(_character);
        var showsBar = _rule.ShowsHealth(_character) && _healthFraction > 0f;

        HealthBar.Visible = showsBar;
        HealthLabel.Visible = showsBar;
        GuildLabel.Visible = showsName && _character.GuildName.Length > 0;
        // TODO: the retheme lane draws the team leader flag, the original's GetLeaderPic, over a leader's name.
        NameLabel.Visible = showsName;

        HasParts = _isBodyShown && (showsName || showsBar);

        if (!HasParts)
        {
            ShowOnScreen(false);
        }
    }
}
