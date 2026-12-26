using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Characters;

public partial class Nameplate : Control
{
    private const int HighestLevelDifference = 7;

    private const int HigherLevelDifference = 5;

    private const int HighLevelDifference = 3;

    private const int EvenLevelDifference = -2;

    private const int LowLevelDifference = -4;

    private const int LowerLevelDifference = -6;

    private const string LevelKey = "hud.level";

    private const float FlightLift = 30f;

    private const float StallSignNameMinimumWidth = 40f;

    private const float StallSignNameWidthLimit = 248f;

    private static readonly StringName FontColorName = "font_color";

    private static readonly StringName ThemeFontName = "font";

    private static readonly StringName ThemeFontSizeName = "font_size";

    private static readonly Vector2 GuildLeaderMarkSize = new Vector2(10f, 8f);

    private static readonly Vector2 ShipGuildLeaderMarkSize = new Vector2(9f, 7f);

    private Localizer _localizer = null!;

    private Node3D _target = null!;

    private Vector3 _headOffset;

    private CharacterState _character = null!;

    private CharacterState _player = null!;

    private CharacterState? _mainCharacter;

    private bool _isShowAllNamesHeld;

    private bool _isShowTeamNamesHeld;

    private bool _isHoveredOrAttacked;

    private bool _isMarked;

    private StringName? _nameColor;

    private bool? _isShipGuildShown;

    private bool _isLeaderShown;

    private float _hpRatio;

    private bool _isBodyShown;

    private SkillStateList? _skillStates;

    private bool _areStateIconsStale;

    private bool _isSpBarShown;

    private bool _isSpeaking;

    private bool _isStallSignHidden;

    private bool _isStallSignHovered;

    private int? _stallLevel;

    // Copies of Visible and ZIndex skip an engine call in each frame where they do not change.
    private bool _isOnScreen;

    private int _zIndex;

    [Export] public Control Lines { get; set; } = null!;

    [Export] public Control StallSignLine { get; set; } = null!;

    [Export] public PanelContainer StallSign { get; set; } = null!;

    [Export] public Label StallSignLabel { get; set; } = null!;

    [Export] public Control StateIconLine { get; set; } = null!;

    [Export] public StateIconRow StateIcons { get; set; } = null!;

    [Export] public Control LeaderMark { get; set; } = null!;

    [Export] public Control GuildLine { get; set; } = null!;

    [Export] public Control GuildLeaderMark { get; set; } = null!;

    [Export] public Label GuildLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public NameplateBarGroup BarGroup { get; set; } = null!;

    [Export] public NameplateShipBar ShipBar { get; set; } = null!;

    [Export] public Label ShipNameLabel { get; set; } = null!;

    public bool HasParts { get; private set; }

    public NameplateRelation Relation { get; private set; }

    public float DrawScale { get; private set; } = 1f;

    public bool IsFlying { get; set; }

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

    public uint CharacterId => _character.WorldId;

    public bool HasStallSign => _stallLevel != null && !_isStallSignHidden;

    private bool IsTeamLook => Relation is NameplateRelation.Own or NameplateRelation.Team;

    private bool IsShip => _character.ShipLook != null;

    private bool IsOwn => _character.IsOwnedBy(_player);

    private CharacterState ControlledCharacter => _mainCharacter ?? _player;

    private bool IsPicked => _isHoveredOrAttacked || _isMarked;

    private bool IsSelling => _stallLevel != null;

    public void Setup(Node3D target, float height, CharacterState character, CharacterState player,
        Localizer localizer)
    {
        _localizer = localizer;
        _target = target;
        _headOffset = Vector3.Up * height;
        _player = player;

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
            UpdateStallSign();
        };

        UpdateStateIcons();
        UpdateStallSign();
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
        GuildLeaderMark.Visible = character.HasGuildLeaderMark;
        ShipNameLabel.Text = character.Name;

        StallSignLabel.Text = character.StallName;
        FitStallSignWidth();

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

    public void ChangePlayer(CharacterState player, CharacterState? mainCharacter)
    {
        if (ReferenceEquals(player, _player) && ReferenceEquals(mainCharacter, _mainCharacter))
        {
            return;
        }

        _player = player;
        _mainCharacter = mainCharacter;

        ShowRelation();
    }

    public void ChangeNameKeys(bool isShowAllNamesHeld, bool isShowTeamNamesHeld)
    {
        if (isShowAllNamesHeld == _isShowAllNamesHeld && isShowTeamNamesHeld == _isShowTeamNamesHeld)
        {
            return;
        }

        _isShowAllNamesHeld = isShowAllNamesHeld;
        _isShowTeamNamesHeld = isShowTeamNamesHeld;

        Arrange();
    }

    public void ChangeStallSignShown(bool isShown)
    {
        if (_isStallSignHidden == !isShown)
        {
            return;
        }

        _isStallSignHidden = !isShown;

        Arrange();
    }

    public void ChangeStallSignHovered(bool isHovered)
    {
        if (isHovered == _isStallSignHovered)
        {
            return;
        }

        _isStallSignHovered = isHovered;
        StallSign.ThemeTypeVariation = isHovered ? StallSignStyle.HoveredSign : StallSignStyle.Sign;
    }

    public bool HasStallSignAt(Vector2 point)
    {
        if (!HasStallSign || !Visible)
        {
            return false;
        }

        var rect = StallSign.GetGlobalRect();

        return new Rect2(Position + ((rect.Position - Position) * DrawScale), rect.Size * DrawScale).HasPoint(point);
    }

    public void ChangePick(bool isHoveredOrAttacked, bool isMarked)
    {
        if (isHoveredOrAttacked == _isHoveredOrAttacked && isMarked == _isMarked)
        {
            return;
        }

        _isHoveredOrAttacked = isHoveredOrAttacked;
        _isMarked = isMarked;

        Arrange();
    }

    public void MoveTo(Vector2 point, int zIndex, float scale)
    {
        point.Y -= IsFlying ? FlightLift * scale : 0f;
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
        Relation = FindRelation();

        if (IsShip != _isShipGuildShown)
        {
            _isShipGuildShown = IsShip;

            GuildLabel.ThemeTypeVariation = IsShip ? NameplateStyle.ShipGuildText : NameplateStyle.GuildText;
            GuildLabel.Uppercase = IsShip;
            GuildLeaderMark.CustomMinimumSize = IsShip ? ShipGuildLeaderMarkSize : GuildLeaderMarkSize;
        }

        _isLeaderShown = IsTeamLook && _character.IsTeamLeader;

        BarGroup.ShowRelation(Relation, IsTeamLook || _isSpBarShown);

        SetNameColor();
        Arrange();
    }

    private NameplateRelation FindRelation()
    {
        if (IsOwn)
        {
            return NameplateRelation.Own;
        }

        if (_character.IsTeamMateOf(ControlledCharacter))
        {
            return NameplateRelation.Team;
        }

        if (CastCheck.IsPlayerKillingEnemy(ControlledCharacter, _character))
        {
            return NameplateRelation.Enemy;
        }

        if (CastCheck.FindLifeTarget(_character.ControlType) is not null)
        {
            return NameplateRelation.Resource;
        }

        return _character.ControlType switch
        {
            CharacterControlType.Npc => NameplateRelation.Npc,
            CharacterControlType.Monster => NameplateRelation.Monster,
            _ => NameplateRelation.Player
        };
    }

    private bool ShouldShowName()
    {
        if (_isShowAllNamesHeld || IsPicked || HasStallSign)
        {
            return true;
        }

        if (_isShowTeamNamesHeld)
        {
            return _character.IsTeamLeader;
        }

        return IsOwn || _character.IsTeamMateOf(ControlledCharacter) || _character.IsNpc;
    }

    private bool ShouldShowHp()
    {
        if ((IsPicked && !IsSelling) || _isShowAllNamesHeld)
        {
            return !_character.IsNpc;
        }

        if (_isShowTeamNamesHeld)
        {
            return _character.IsTeamLeader;
        }

        return IsOwn || _character.IsTeamMateOf(ControlledCharacter);
    }

    // TODO: follow the player's level changes too; the monster name color reads the player state of the setup or
    // of the last team leader change.
    private StringName? SelectNameColor()
    {
        return Relation switch
        {
            NameplateRelation.Team => NameplateStyle.TeamName,
            NameplateRelation.Npc => NameplateStyle.NpcName,
            NameplateRelation.Enemy => NameplateStyle.EnemyName,
            NameplateRelation.Monster =>
                NameplateStyle.FindLevelColorName(SelectLevelColor(_character.Level - _player.Level)),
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

        var shouldShowStates = (_isShowAllNamesHeld || (_isHoveredOrAttacked && !IsSelling)) && !IsOwn
            && !_character.IsNpc;

        if (shouldShowStates && _areStateIconsStale)
        {
            _areStateIconsStale = false;
            StateIcons.SetStates(StateIconOrder.SelectRowStates(_skillStates.States));
        }

        StateIconLine.Visible = shouldShowStates && StateIcons.Icons.Count > 0;
    }

    private void UpdateStallSign()
    {
        var level = _skillStates != null ? StallStand.FindLevel(_skillStates) : null;

        if (level == _stallLevel)
        {
            return;
        }

        _stallLevel = level;
        StallSignLabel.ThemeTypeVariation = level == StallStand.HighestLevel
            ? StallSignStyle.HighestLevelName
            : StallSignStyle.Name;
        FitStallSignWidth();

        Arrange();
    }

    private void FitStallSignWidth()
    {
        var font = StallSignLabel.GetThemeFont(ThemeFontName);
        var fontSize = StallSignLabel.GetThemeFontSize(ThemeFontSizeName);
        var width = font.GetStringSize(StallSignLabel.Text, HorizontalAlignment.Left, -1, fontSize).X;

        StallSignLabel.CustomMinimumSize = new Vector2(
            Mathf.Clamp(Mathf.Ceil(width), StallSignNameMinimumWidth, StallSignNameWidthLimit),
            StallSignLabel.CustomMinimumSize.Y);
    }

    private void Arrange()
    {
        var shouldShowName = ShouldShowName();
        var shouldShowBarGroup = ShouldShowHp() && _hpRatio > 0f;

        GuildLine.Visible = shouldShowName && _character.GuildName.Length > 0;
        LeaderMark.Visible = shouldShowName && _isLeaderShown;
        NameLabel.Visible = shouldShowName || _isSpeaking;
        ShipNameLabel.Visible = shouldShowName && IsShip;
        BarGroup.Visible = shouldShowBarGroup && !IsShip;
        ShipBar.Visible = shouldShowBarGroup && IsShip;

        StallSignLine.Visible = HasStallSign;

        HasParts = _isBodyShown && (shouldShowName || _isSpeaking || shouldShowBarGroup || HasStallSign);

        UpdateStateIcons();

        if (!HasParts)
        {
            ShowOnScreen(false);
        }
    }
}
