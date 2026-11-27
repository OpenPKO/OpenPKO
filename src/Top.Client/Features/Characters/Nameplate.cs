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

    private bool? _isShipGuildShown;

    private bool _isLeaderShown;

    private float _hpRatio;

    private bool _isBodyShown;

    private SkillStateList? _skillStates;

    private bool _areStateIconsStale;

    private bool _isSpBarShown;

    private bool _isSpeaking;

    // Copies of Visible and ZIndex skip an engine call in each frame where they do not change.
    private bool _isOnScreen;

    private int _zIndex;

    [Export] public Control Lines { get; set; } = null!;

    [Export] public Control StateIconLine { get; set; } = null!;

    [Export] public StateIconRow StateIcons { get; set; } = null!;

    [Export] public Control LeaderMark { get; set; } = null!;

    [Export] public Label GuildLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public NameplateBarGroup BarGroup { get; set; } = null!;

    [Export] public NameplateShipBar ShipBar { get; set; } = null!;

    [Export] public Label ShipNameLabel { get; set; } = null!;

    public bool HasParts { get; private set; }

    public float DrawScale { get; private set; } = 1f;

    public Vector2 TopCentre => Position + new Vector2(0f, Lines.Position.Y * DrawScale);

    public bool IsBodyShown
    {
        get => _isBodyShown;
        set
        {
            _isBodyShown = value;

            Arrange();
        }
    }

    public bool IsSpBarShown
    {
        get => _isSpBarShown;
        set
        {
            if (value == _isSpBarShown)
            {
                return;
            }

            _isSpBarShown = value;

            ShowRelation();
        }
    }

    public bool IsSpeaking
    {
        get => _isSpeaking;
        set
        {
            if (value == _isSpeaking)
            {
                return;
            }

            _isSpeaking = value;

            Arrange();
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

        var maxHp = Mathf.Max(character.MaxHp, 0);
        var hp = Mathf.Clamp(character.Hp, 0, maxHp);
        var maxSp = Mathf.Max(character.MaxSp, 0);
        var sp = Mathf.Clamp(character.Sp, 0, maxSp);

        _hpRatio = maxHp > 0 ? (float)hp / maxHp : 0f;

        // TODO: an NPC shows its function after its name, on the name line, when the client has it.
        UpdateNameText();
        NameLabel.ThemeTypeVariation = IsShip ? NameplateStyle.ShipOwnerText : NameplateStyle.Text;
        GuildLabel.Text = character.GuildName;
        ShipNameLabel.Text = character.Name;

        BarGroup.SetLevel(character.Level);
        BarGroup.ShowAmounts(_hpRatio, maxSp > 0 ? (float)sp / maxSp : 0f);
        ShipBar.Ratio = _hpRatio;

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

    public void MoveTo(Vector2 point, int zIndex, float scale)
    {
        Position = point;
        DrawScale = scale;
        RenderingServer.CanvasItemSetTransform(GetCanvasItem(),
            new Transform2D(0f, new Vector2(scale, scale), 0f, point));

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

        if (IsShip != _isShipGuildShown)
        {
            _isShipGuildShown = IsShip;

            GuildLabel.ThemeTypeVariation = IsShip ? NameplateStyle.ShipGuildText : NameplateStyle.GuildText;
            GuildLabel.Uppercase = IsShip;
        }

        _isLeaderShown = IsTeamLook && NameplateRule.IsTeamLeader(_character);

        BarGroup.ShowRelation(_relation, IsTeamLook || _isSpBarShown);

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
        var shouldShowBarGroup = _rule.ShouldShowHp(_character) && _hpRatio > 0f;

        GuildLabel.Visible = shouldShowName && _character.GuildName.Length > 0;
        LeaderMark.Visible = shouldShowName && _isLeaderShown;
        NameLabel.Visible = shouldShowName || _isSpeaking;
        ShipNameLabel.Visible = shouldShowName && IsShip;
        BarGroup.Visible = shouldShowBarGroup && !IsShip;
        ShipBar.Visible = shouldShowBarGroup && IsShip;

        HasParts = _isBodyShown && (shouldShowName || _isSpeaking || shouldShowBarGroup);

        UpdateStateIcons();

        if (!HasParts)
        {
            ShowOnScreen(false);
        }
    }
}
