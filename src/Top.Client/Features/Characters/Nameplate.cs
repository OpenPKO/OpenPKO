using Godot;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Characters;

public partial class Nameplate : Control
{
    private const int HighestLevelDifference = 7;

    private const int HigherLevelDifference = 5;

    private const int HighLevelDifference = 3;

    private const int EvenLevelDifference = -2;

    private const int LowLevelDifference = -4;

    private const int LowerLevelDifference = -6;

    private static readonly StringName FontColorName = "font_color";

    private Node3D _target = null!;

    private Vector3 _headOffset;

    private CharacterState _character = null!;

    private NameplateRule _rule;

    private NameplateRelation _relation;

    private StringName? _nameColor;

    private bool? _isTeamLookShown;

    private bool _isLeaderShown;

    private float _healthFraction;

    private bool _isBodyShown;

    // Copies of Visible and ZIndex skip an engine call in each frame where they do not change.
    private bool _isOnScreen;

    private int _zIndex;

    [Export] public Control GuildLine { get; set; } = null!;

    [Export] public Control LeaderMark { get; set; } = null!;

    [Export] public Label GuildLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public NameplateBarGroup BarGroup { get; set; } = null!;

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

    private bool IsTeamLook => _relation is NameplateRelation.Own or NameplateRelation.Team;

    public void Setup(Node3D target, float height, CharacterState character, NameplateRule rule)
    {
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

    public void ChangeCharacter(CharacterState character)
    {
        _character = character;

        var maxHealth = Mathf.Max(character.MaxHealth, 0);
        var health = Mathf.Clamp(character.Health, 0, maxHealth);
        var maxMana = Mathf.Max(character.MaxMana, 0);
        var mana = Mathf.Clamp(character.Mana, 0, maxMana);

        _healthFraction = maxHealth > 0 ? (float)health / maxHealth : 0f;

        // TODO: an NPC shows its function on the guild line, when the client has it.
        NameLabel.Text = character.Name;
        GuildLabel.Text = character.GuildName;

        BarGroup.ShowLevel(character.Level);
        BarGroup.ShowAmounts(_healthFraction, maxMana > 0 ? (float)mana / maxMana : 0f);

        ShowRelation();
    }

    public void ChangeRule(NameplateRule rule)
    {
        _rule = rule;

        ShowRelation();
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

    private static StringName? SelectLevelColor(int difference)
    {
        return difference switch
        {
            >= HighestLevelDifference => NameplateStyle.LevelHighestName,
            >= HigherLevelDifference => NameplateStyle.LevelHigherName,
            >= HighLevelDifference => NameplateStyle.LevelHighName,
            >= EvenLevelDifference => null,
            >= LowLevelDifference => NameplateStyle.LevelLowName,
            >= LowerLevelDifference => NameplateStyle.LevelLowerName,
            _ => NameplateStyle.LevelLowestName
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

        if (IsTeamLook != _isTeamLookShown)
        {
            _isTeamLookShown = IsTeamLook;

            GuildLabel.ThemeTypeVariation = IsTeamLook ? NameplateStyle.TeamGuildText : NameplateStyle.GuildText;
            GuildLabel.Uppercase = !IsTeamLook;
        }

        if (isLeader != _isLeaderShown)
        {
            _isLeaderShown = isLeader;
            LeaderMark.Visible = isLeader;
        }

        BarGroup.ShowRelation(_relation, isLeader);

        ShowNameColor();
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
            NameplateRelation.Monster => SelectLevelColor(_character.Level - _rule.Player.Level),
            _ => null
        };
    }

    private void ShowNameColor()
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

    private void Arrange()
    {
        var shouldShowName = _rule.ShouldShowName(_character);
        var shouldShowBarGroup = _rule.ShouldShowHealth(_character) && _healthFraction > 0f;

        GuildLine.Visible = shouldShowName && _character.GuildName.Length > 0;
        NameLabel.Visible = shouldShowName;
        BarGroup.Visible = shouldShowBarGroup;

        HasParts = _isBodyShown && (shouldShowName || shouldShowBarGroup);

        if (!HasParts)
        {
            ShowOnScreen(false);
        }
    }
}
