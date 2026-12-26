using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public partial class SkillWindow : WindowFrame
{
    private const string ActiveLevelKey = "skill-window.level.active";

    private const string PassiveLevelKey = "skill-window.level.passive";

    private const string DefaultLevelKey = "skill-window.level.default";

    private readonly List<SkillRow> _rows = [];

    private SkillTable _skills = null!;

    private SkillBag _skillBag = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private CharacterState? _player;

    private SkillStateList _skillStates = new(new SkillStateTable([]));

    private SkillRow? _hoveredRow;

    private SkillRow? _draggedRow;

    [Signal]
    public delegate void SkillUpgradeRequestedEventHandler(int skillId);

    [Signal]
    public delegate void SkillUseRequestedEventHandler(int skillId);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Button FightTab { get; set; } = null!;

    [Export] public Button LifeTab { get; set; } = null!;

    [Export] public Button SailTab { get; set; } = null!;

    [Export] public Control PointsHeader { get; set; } = null!;

    [Export] public Label PointsCount { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    [Export] public SkillTooltip Tooltip { get; set; } = null!;

    public bool IsOnShip { get; set; }

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
        FightTab.Pressed += UpdateRows;
        LifeTab.Pressed += UpdateRows;
        SailTab.Pressed += UpdateRows;
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                UpdateRows();
            }
            else
            {
                Tooltip.Hide();
            }
        };
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        var now = DateTime.UtcNow;

        foreach (var row in _rows)
        {
            if (row.Visible)
            {
                row.IconCell.SetCooldown(_skillBag.CooldownClock.MeasureLeft(row.Skill.Id, now));
            }
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            _draggedRow?.IconCell.SetDragged(false);
            _draggedRow = null;
        }
    }

    public void Setup(SkillTable skills, SkillBag skillBag, TextureCache textureCache, Localizer localizer)
    {
        _skills = skills;
        _skillBag = skillBag;
        _textureCache = textureCache;
        _localizer = localizer;
        Tooltip.Setup(localizer);

        skillBag.Changed += () =>
        {
            if (Visible)
            {
                UpdateRows();
            }
        };
    }

    public void SetPlayer(CharacterState player)
    {
        var isChanged = player.Job != _player?.Job || player.SkillPoints != _player.SkillPoints ||
                        player.LifeSkillPoints != _player.LifeSkillPoints;

        _player = player;

        if (Visible && isChanged)
        {
            UpdateRows();
        }
    }

    public void SetSkillStates(SkillStateList states)
    {
        _skillStates = states;

        if (Visible)
        {
            UpdateRows();
        }
    }

    private void UpdateRows()
    {
        var points = CountTabPoints();
        var skills = _skillBag.Skills
            .Select(skill => new ShownSkill(skill, _skills.TryGetById(skill.Id, out var entry) ? entry : null))
            .Where(shown => shown.Entry is { IconPath: not null } && IsInShownTab(shown.Entry.Category))
            .ToList();

        PointsHeader.Visible = points != null;
        PointsCount.Text = points?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

        while (_rows.Count < skills.Count)
        {
            _rows.Add(AddRow());
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            _rows[index].Visible = index < skills.Count;

            if (index < skills.Count)
            {
                UpdateRow(_rows[index], skills[index].Entry!, skills[index].Skill, points);
            }
        }

        UpdateTooltip();
    }

    private int? CountTabPoints()
    {
        if (SailTab.ButtonPressed)
        {
            return null;
        }

        return LifeTab.ButtonPressed ? _player?.LifeSkillPoints ?? 0 : _player?.SkillPoints ?? 0;
    }

    private bool IsInShownTab(SkillCategory category)
    {
        return category switch
        {
            SkillCategory.Fight => FightTab.ButtonPressed,
            SkillCategory.Sail => SailTab.ButtonPressed,
            _ => LifeTab.ButtonPressed,
        };
    }

    private void UpdateRow(SkillRow row, SkillEntry entry, BagSkill skill, int? points)
    {
        var topLevel = points == null ? null : SkillBag.FindTopLevel(entry, _player?.Job ?? 0);
        var isAtTopLevel = skill.Level >= topLevel;

        row.SetSkill(entry, skill, ToLevelText(entry, skill), canUpgrade: points > 0 && skill.Level < topLevel,
            isAtTopLevel);
        row.IconCell.ToggleFrame.Visible = _skillStates.HasToggleState(entry);
    }

    private string ToLevelText(SkillEntry entry, BagSkill skill)
    {
        var arguments = new Dictionary<string, object> { ["level"] = skill.Level, ["cost"] = skill.SpCost };
        var key = entry.Type switch
        {
            SkillType.Active => ActiveLevelKey,
            SkillType.Passive => PassiveLevelKey,
            _ => DefaultLevelKey,
        };

        return _localizer.Text(key, arguments);
    }

    private SkillRow AddRow()
    {
        var row = RowScene.Instantiate<SkillRow>();

        Rows.AddChild(row);
        row.IconCell.Setup(_textureCache);
        row.MouseEntered += () => HoverRow(row);
        row.MouseExited += () => HoverRow(null);
        row.UpgradeButton.Pressed += () => EmitSignal(SignalName.SkillUpgradeRequested, row.Skill.Id);
        row.GuiInput += received => ClickRow(row, received);
        row.SetDragForwarding(Callable.From<Vector2, Variant>(_ => DragSkill(row)),
            Callable.From<Vector2, Variant, bool>((_, _) => false), Callable.From<Vector2, Variant>((_, _) => { }));

        return row;
    }

    private Variant DragSkill(SkillRow row)
    {
        row.SetDragPreview(new DragIcon(row.IconCell.Icon));
        row.IconCell.SetDragged(true);
        _draggedRow = row;

        return new DragPayload { Source = DragSource.SkillWindow, SkillId = row.Skill.Id };
    }

    private void ClickRow(SkillRow row, InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true })
        {
            EmitSignal(SignalName.SkillUseRequested, row.Skill.Id);
        }
    }

    private void HoverRow(SkillRow? row)
    {
        _hoveredRow = row;
        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        if (_hoveredRow is not { Visible: true })
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowSkill(_hoveredRow.Entry, _hoveredRow.Skill, _player?.Job ?? 0, IsOnShip,
            _hoveredRow.GetGlobalRect(), _skillStates.HasToggleState(_hoveredRow.Entry));
    }

    private record ShownSkill(BagSkill Skill, SkillEntry? Entry);
}
