using System.Collections.Generic;
using Godot;
using Top.Client.Features.SkillStates;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Characters;

public partial class Nameplate : Control
{
    private const int HighestLevelDifference = 7;

    private const int HigherLevelDifference = 5;

    private const int HighLevelDifference = 3;

    private const int EvenLevelDifference = -2;

    private const int LowLevelDifference = -4;

    private const int LowerLevelDifference = -6;

    private const string LevelKey = "hud.level";

    private static readonly StringName FontColorName = "font_color";

    private Localizer _localizer = null!;

    private Node3D _target = null!;

    private Vector3 _headOffset;

    private CharacterState _character = null!;

    private NameplateRule _rule;

    private NameplateRelation _relation;

    private StringName? _nameColor;

    private bool? _isTeamGuildShown;

    private bool _isLeaderShown;

    private float _healthRatio;

    private bool _isBodyShown;

    private SkillStateList? _skillStates;

    private bool _areStateIconsStale;

    private bool _isManaBarShown;

    // Copies of Visible and ZIndex skip an engine call in each frame where they do not change.
    private bool _isOnScreen;

    private int _zIndex;

    [Export] public Control StateIconLine { get; set; } = null!;

    [Export] public StateIconRow StateIcons { get; set; } = null!;

    [Export] public Control GuildLine { get; set; } = null!;

    [Export] public Control LeaderMark { get; set; } = null!;

    [Export] public Label GuildLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public NameplateBarGroup BarGroup { get; set; } = null!;

    [Export] public NameplateShipBar ShipBar { get; set; } = null!;

    [Export] public Label ShipNameLabel { get; set; } = null!;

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

    public bool IsManaBarShown
    {
        get => _isManaBarShown;
        set
        {
            if (value == _isManaBarShown)
            {
                return;
            }

            _isManaBarShown = value;

            ShowRelation();
        }
    }

    public Vector3 HeadPosition => _target.ToGlobal(_headOffset);

    private bool IsTeamLook => _relation is NameplateRelation.Own or NameplateRelation.Team;

    private bool IsShip => _character.ShipLook != null;

    public void Setup(Node3D target, float height, CharacterState character, NameplateRule rule, Localizer localizer)
    {
        _localizer = localizer;
        _target = target;
        _headOffset = Vector3.Up * height;
        _rule = rule;

        ChangeCharacter(character);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && _nameColor != null)
        {
            NameLabel.AddThemeColorOverride(FontColorName, NameLabel.GetThemeColor(_nameColor, NameplateStyle.Text));
        }
    }

    public void SetSkillStates(SkillStateList skillStates, TextureCache textureCache)
    {
        _skillStates = skillStates;
        _areStateIconsStale = true;

        StateIcons.Setup(textureCache);
        skillStates.Changed += _ =>
        {
            _areStateIconsStale = true;
            UpdateStateIcons();
        };

        UpdateStateIcons();
    }

    public void ChangeCharacter(CharacterState character)
    {
        _character = character;

        var maxHealth = Mathf.Max(character.MaxHealth, 0);
        var health = Mathf.Clamp(character.Health, 0, maxHealth);
        var maxMana = Mathf.Max(character.MaxMana, 0);
        var mana = Mathf.Clamp(character.Mana, 0, maxMana);

        _healthRatio = maxHealth > 0 ? (float)health / maxHealth : 0f;

        // TODO: an NPC shows its function after its name, on the name line, when the client has it.
        UpdateNameText();
        NameLabel.ThemeTypeVariation = IsShip ? NameplateStyle.ShipOwnerText : NameplateStyle.Text;
        GuildLabel.Text = character.GuildName;
        ShipNameLabel.Text = character.Name;

        BarGroup.SetLevel(character.Level);
        BarGroup.ShowAmounts(_healthRatio, maxMana > 0 ? (float)mana / maxMana : 0f);
        ShipBar.Ratio = _healthRatio;

        ShowRelation();
    }

    public void UpdateNameText()
    {
        var name = IsShip ? _character.OwnerName : _character.Name;

        NameLabel.Text = _character.ControlType == CharacterControlType.Monster
            ? $"{_localizer.Text(LevelKey, new Dictionary<string, object> { ["level"] = _character.Level })} {name}"
            : name;
    }

    public void ChangeRule(NameplateRule rule)
    {
        _rule = rule;

        ShowRelation();
    }

    public void MoveTo(Vector2 point, int zIndex)
    {
        Position = point;
        RenderingServer.CanvasItemSetTransform(GetCanvasItem(), new Transform2D(0f, point));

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

    public static LevelColor SelectLevelColor(int difference)
    {
        return difference switch
        {
            >= HighestLevelDifference => LevelColor.Highest,
            >= HigherLevelDifference => LevelColor.Higher,
            >= HighLevelDifference => LevelColor.High,
            >= EvenLevelDifference => LevelColor.Even,
            >= LowLevelDifference => LevelColor.Low,
            >= LowerLevelDifference => LevelColor.Lower,
            _ => LevelColor.Lowest
        };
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

    private void ShowRelation()
    {
        _relation = _rule.RelationOf(_character);

        var isLeader = IsTeamLook && NameplateRule.IsTeamLeader(_character);

        var isTeamGuild = IsTeamLook && !IsShip;

        if (isTeamGuild != _isTeamGuildShown)
        {
            _isTeamGuildShown = isTeamGuild;

            GuildLabel.ThemeTypeVariation = isTeamGuild ? NameplateStyle.TeamGuildText : NameplateStyle.GuildText;
            GuildLabel.Uppercase = !isTeamGuild;
        }

        if (isLeader != _isLeaderShown)
        {
            _isLeaderShown = isLeader;
            LeaderMark.Visible = isLeader;
        }

        BarGroup.ShowRelation(_relation, isLeader,
            IsTeamLook || _isManaBarShown);

        SetNameColor();
        Arrange();
    }

    // TODO: follow the player's level changes too; the monster name color reads the player state of the setup or
    // of the last team leader change.
    private StringName? SelectNameColor()
    {
        return _relation switch
        {
            NameplateRelation.Team => NameplateStyle.TeamName,
            NameplateRelation.Npc => NameplateStyle.NpcName,
            NameplateRelation.Enemy => NameplateStyle.EnemyName,
            NameplateRelation.Monster =>
                NameplateStyle.FindLevelColorName(SelectLevelColor(_character.Level - _rule.Player.Level)),
            _ => null
        };
    }

    private void SetNameColor()
    {
        var nameColor = SelectNameColor();

        if (nameColor == _nameColor)
        {
            return;
        }

        _nameColor = nameColor;

        if (nameColor != null)
        {
            NameLabel.AddThemeColorOverride(FontColorName, NameLabel.GetThemeColor(nameColor, NameplateStyle.Text));
        }
        else
        {
            NameLabel.RemoveThemeColorOverride(FontColorName);
        }
    }

    private void UpdateStateIcons()
    {
        if (_skillStates == null)
        {
            return;
        }

        var shouldShowStates = _rule.ShouldShowStates(_character);

        if (shouldShowStates && _areStateIconsStale)
        {
            _areStateIconsStale = false;
            StateIcons.SetStates(StateIconOrder.SelectRowStates(_skillStates.States));
        }

        StateIconLine.Visible = shouldShowStates && StateIcons.Icons.Count > 0;
    }

    private void Arrange()
    {
        var shouldShowName = _rule.ShouldShowName(_character);
        var shouldShowBarGroup = _rule.ShouldShowHealth(_character) && _healthRatio > 0f;

        GuildLine.Visible = shouldShowName && _character.GuildName.Length > 0;
        NameLabel.Visible = shouldShowName;
        ShipNameLabel.Visible = shouldShowName && IsShip;
        BarGroup.Visible = shouldShowBarGroup && !IsShip;
        ShipBar.Visible = shouldShowBarGroup && IsShip;

        HasParts = _isBodyShown && (shouldShowName || shouldShowBarGroup);

        UpdateStateIcons();

        if (!HasParts)
        {
            ShowOnScreen(false);
        }
    }
}
