using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Features.Characters.Info;

public partial class CharacterInfoWindow : WindowFrame
{
    private const string NoGuildText = "\u2014";

    private const char MinusSign = '\u2212';

    private const int AttackSpeedScale = 100_000;

    private const int UnknownAttackSpeed = -1;

    private const int BaseStatRowHeight = 22;

    private const int StatRowHeight = 18;

    private const int StatRowSeparation = 8;

    private const int StatBaseWidth = 40;

    private const int StatBonusWidth = 40;

    private const int StatTotalWidth = 44;

    private const int SpendPointSize = 22;

    private const string SpendPointIcon = "add";

    private const double MillisecondsPerSecond = 1000;

    private const string AttacksPerSecondFormat = "0.00";

    private const float LineTooltipGap = 2f;

    private const string NameTitleKey = "character-info.name";

    private const string JobTitleKey = "character-info.job";

    private const string GuildTitleKey = "character-info.guild";

    private const string BaseStatTypeLineKey = "character-info.tooltip.base-stat";

    private const string AttackTypeLineKey = "character-info.section.attack";

    private const string DefenseTypeLineKey = "character-info.section.defense";

    private const string VitalityTypeLineKey = "character-info.section.vitality";

    private static readonly StringName SeparationName = "separation";

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private static readonly StringName NormalStyleName = "normal";

    private static readonly LocalizedText BaseRowLabel = new("character-info.tooltip.base");

    private static readonly LocalizedText BonusRowLabel = new("character-info.tooltip.bonus");

    private static readonly LocalizedText TotalRowLabel = new("character-info.tooltip.total");

    private static readonly LocalizedText AttacksPerSecondRowLabel = new("character-info.tooltip.attacks-per-second");

    private static readonly StatLine[] BaseStatLines =
    [
        new(CharacterStat.Strength, "character-info.stat.strength"),
        new(CharacterStat.Agility, "character-info.stat.agility"),
        new(CharacterStat.Constitution, "character-info.stat.constitution"),
        new(CharacterStat.Spirit, "character-info.stat.spirit"),
        new(CharacterStat.Accuracy, "character-info.stat.accuracy"),
    ];

    private static readonly StatLine[] AttackStatLines =
    [
        new(CharacterStat.MinAttack, "character-info.stat.min-attack"),
        new(CharacterStat.MaxAttack, "character-info.stat.max-attack"),
        new(CharacterStat.HitRate, "character-info.stat.hit-rate"),
        new(CharacterStat.CriticalChance, "character-info.stat.critical-chance"),
        new(CharacterStat.AttackSpeed, "character-info.stat.attack-speed"),
    ];

    private static readonly StatLine[] DefenseStatLines =
    [
        new(CharacterStat.Defense, "character-info.stat.defense"),
        new(CharacterStat.PhysicalResist, "character-info.stat.physical-resist"),
        new(CharacterStat.DodgeRate, "character-info.stat.dodge-rate"),
    ];

    private static readonly StatLine[] VitalityStatLines =
    [
        new(CharacterStat.Hp, "character-info.stat.max-hp"),
        new(CharacterStat.Sp, "character-info.stat.max-sp"),
        new(CharacterStat.HpRecovery, "character-info.stat.hp-recovery"),
        new(CharacterStat.SpRecovery, "character-info.stat.sp-recovery"),
        new(CharacterStat.MoveSpeed, "character-info.stat.move-speed"),
    ];

    private readonly List<StatRow> _statRows = [];

    private JobTable _jobs = null!;

    private Localizer _localizer = null!;

    private CharacterState? _player;

    private StatRow? _hoveredRow;

    [Signal] public delegate void StatPointSpendRequestedEventHandler(CharacterStat stat);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Label NameValue { get; set; } = null!;

    [Export] public Label JobValue { get; set; } = null!;

    [Export] public Label GuildValue { get; set; } = null!;

    [Export] public Label LevelValue { get; set; } = null!;

    [Export] public Label ExperienceValue { get; set; } = null!;

    [Export] public Label HpValue { get; set; } = null!;

    [Export] public Label SpValue { get; set; } = null!;

    [Export] public Label RebirthLevelValue { get; set; } = null!;

    [Export] public Label RebirthExperienceValue { get; set; } = null!;

    [Export] public Label SkillPointsValue { get; set; } = null!;

    [Export] public Label StatPointsValue { get; set; } = null!;

    [Export] public Label FameValue { get; set; } = null!;

    [Export] public Container BaseStats { get; set; } = null!;

    [Export] public Container AttackStats { get; set; } = null!;

    [Export] public Container DefenseStats { get; set; } = null!;

    [Export] public Container VitalityStats { get; set; } = null!;

    [Export] public Tooltip LineTooltip { get; set; } = null!;

    [Export] public ItemTooltipGroup StatTooltip { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                Refresh();
            }
            else
            {
                LineTooltip.Hide();
                HideStatTooltip();
            }
        };
        AddLineTooltip(NameValue, NameTitleKey);
        AddLineTooltip(JobValue, JobTitleKey);
        AddLineTooltip(GuildValue, GuildTitleKey);
    }

    public void Setup(JobTable jobs, Localizer localizer)
    {
        _jobs = jobs;
        _localizer = localizer;

        StatTooltip.Setup(localizer);
        AddStatRows(BaseStats, BaseStatLines, BaseStatTypeLineKey, BaseStatRowHeight, CharacterInfoStyle.BaseStatName,
            CharacterInfoStyle.BaseStatTotal, canSpendPoints: true);
        AddStatRows(AttackStats, AttackStatLines, AttackTypeLineKey, StatRowHeight, CharacterInfoStyle.LineKey,
            CharacterInfoStyle.StatTotal, canSpendPoints: false);
        AddStatRows(DefenseStats, DefenseStatLines, DefenseTypeLineKey, StatRowHeight, CharacterInfoStyle.LineKey,
            CharacterInfoStyle.StatTotal, canSpendPoints: false);
        AddStatRows(VitalityStats, VitalityStatLines, VitalityTypeLineKey, StatRowHeight, CharacterInfoStyle.LineKey,
            CharacterInfoStyle.StatTotal, canSpendPoints: false);
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        if (Visible)
        {
            Refresh();
        }
    }

    private void AddLineTooltip(Label value, string titleKey)
    {
        value.MouseEntered += () =>
        {
            if (!IsCut(value))
            {
                return;
            }

            LineTooltip.SetTexts(_localizer.Text(titleKey), value.Text);
            LineTooltip.MoveUnder(value.GetParent<Control>().GetGlobalRect(), LineTooltipGap);
            LineTooltip.Show();
        };
        value.MouseExited += LineTooltip.Hide;
    }

    private static bool IsCut(Label label)
    {
        var textWidth = label.GetThemeFont(FontName)
            .GetStringSize(label.Text, fontSize: label.GetThemeFontSize(FontSizeName)).X;

        return textWidth > label.Size.X - label.GetThemeStylebox(NormalStyleName).GetMinimumSize().X;
    }

    private void AddStatRows(Container parent, IEnumerable<StatLine> lines, string typeLineKey, int height,
        StringName nameVariation, StringName totalVariation, bool canSpendPoints)
    {
        foreach (var line in lines)
        {
            var row = new HBoxContainer
            {
                CustomMinimumSize = new Vector2(0, height),
                MouseFilter = MouseFilterEnum.Pass,
            };
            var name = new Label
            {
                ThemeTypeVariation = nameVariation,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                VerticalAlignment = VerticalAlignment.Center,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };

            row.AddThemeConstantOverride(SeparationName, StatRowSeparation);
            _localizer.Bind(name, Label.PropertyName.Text, line.TextKey);
            row.AddChild(name);

            var baseValue = AddStatPart(row, CharacterInfoStyle.StatBase, StatBaseWidth);
            var bonus = AddStatPart(row, CharacterInfoStyle.StatBonus, StatBonusWidth);
            var total = AddStatPart(row, totalVariation, StatTotalWidth);
            var spendPointSlot = new Control
            {
                CustomMinimumSize = new Vector2(SpendPointSize, 0),
                MouseFilter = MouseFilterEnum.Ignore,
            };

            row.AddChild(spendPointSlot);

            var spendPointButton = canSpendPoints ? AddSpendPointButton(spendPointSlot, line.Stat) : null;

            var statRow = new StatRow(line, typeLineKey, baseValue, bonus, total, spendPointButton);

            row.MouseEntered += () =>
            {
                _hoveredRow = statRow;
                ShowStatTooltip();
            };
            row.GuiInput += input =>
            {
                if (input is InputEventMouseMotion motion && _hoveredRow == statRow)
                {
                    StatTooltip.MoveTo(motion.GlobalPosition);
                }
            };
            row.MouseExited += () =>
            {
                if (_hoveredRow == statRow)
                {
                    HideStatTooltip();
                }
            };
            parent.AddChild(row);
            _statRows.Add(statRow);
        }
    }

    private void ShowStatTooltip()
    {
        if (_hoveredRow is not { } row || _player is not { } player)
        {
            StatTooltip.Hide();

            return;
        }

        var stat = row.Line.Stat;
        var baseValue = ToShownValue(stat, player.BaseStats.GetValueOrDefault(stat));
        var total = ToShownValue(stat, player.Stats.GetValueOrDefault(stat));
        var bonus = total - baseValue;
        var rows = new List<ItemRow>
        {
            new(BaseRowLabel, ToText(baseValue), ItemRowKind.Stat),
            new(BonusRowLabel, bonus == 0 ? ToText(0) : ToSignedText(bonus), bonus switch
            {
                > 0 => ItemRowKind.Bonus,
                < 0 => ItemRowKind.UnmetRequirement,
                _ => ItemRowKind.Requirement,
            }),
            new(TotalRowLabel, ToText(total), ItemRowKind.Stat),
        };

        if (stat == CharacterStat.AttackSpeed && player.Stats.GetValueOrDefault(stat) is > 0 and var interval)
        {
            rows.Add(new ItemRow(AttacksPerSecondRowLabel,
                (MillisecondsPerSecond / interval).ToString(AttacksPerSecondFormat, CultureInfo.InvariantCulture),
                ItemRowKind.Stat));
        }

        var description = new ItemDescription(_localizer.Text(row.Line.TextKey), null, false, null, null, null,
            _localizer.Text(row.TypeLineKey), null, [], [], rows, [], ItemRestrictions.None, null, null, false, null);

        StatTooltip.ShowItemAtPointer(description, GetGlobalMousePosition());
    }

    private void HideStatTooltip()
    {
        _hoveredRow = null;
        StatTooltip.Hide();
    }

    private Button AddSpendPointButton(Control slot, CharacterStat stat)
    {
        var button = new Button
        {
            ThemeTypeVariation = CharacterInfoStyle.SpendPointButton,
            Text = SpendPointIcon,
            FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Pass,
            CustomMinimumSize = new Vector2(SpendPointSize, SpendPointSize),
            Visible = false,
        };

        button.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.Pressed += () => EmitSignal(SignalName.StatPointSpendRequested, Variant.From(stat));
        slot.AddChild(button);

        return button;
    }

    private static Label AddStatPart(Container row, StringName variation, int width)
    {
        var part = new Label
        {
            ThemeTypeVariation = variation,
            CustomMinimumSize = new Vector2(width, 0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };

        row.AddChild(part);

        return part;
    }

    private void Refresh()
    {
        if (_player is not { } player)
        {
            return;
        }

        var hasGuild = player.GuildId != 0;

        NameValue.Text = player.Name;
        JobValue.Text = _jobs.NameOf(player.Job);
        GuildValue.Text = hasGuild ? player.GuildName : NoGuildText;
        GuildValue.ThemeTypeVariation = hasGuild ? CharacterInfoStyle.LineValue : CharacterInfoStyle.EmptyLineValue;
        LevelValue.Text = ToText(player.Level);
        ExperienceText.SetExperience(ExperienceValue, _localizer, player.Experience, player.LevelThreshold,
            player.NextLevelThreshold);
        HpValue.Text = ToAmountText(player.Hp, player.MaxHp);
        SpValue.Text = ToAmountText(player.Sp, player.MaxSp);
        RebirthLevelValue.Text = ToText(player.RebirthLevel);
        RebirthExperienceValue.Text = player.RebirthExperience.ToString(CultureInfo.InvariantCulture);
        SkillPointsValue.Text = ToText(player.SkillPoints);
        StatPointsValue.Text = ToText(player.StatPoints);
        FameValue.Text = ToText(player.Fame);

        foreach (var row in _statRows)
        {
            ShowStat(row, player);

            if (row.SpendPointButton != null)
            {
                row.SpendPointButton.Visible = player.StatPoints > 0;
            }
        }

        if (_hoveredRow != null)
        {
            ShowStatTooltip();
        }
    }

    private static void ShowStat(StatRow row, CharacterState player)
    {
        var baseValue = ToShownValue(row.Line.Stat, player.BaseStats.GetValueOrDefault(row.Line.Stat));
        var total = ToShownValue(row.Line.Stat, player.Stats.GetValueOrDefault(row.Line.Stat));
        var bonus = total - baseValue;

        row.Base.Text = ToText(baseValue);
        row.Total.Text = ToText(total);
        row.Bonus.Text = bonus == 0 ? string.Empty : ToSignedText(bonus);
        row.Bonus.ThemeTypeVariation = bonus < 0 ? CharacterInfoStyle.NegativeStatBonus : CharacterInfoStyle.StatBonus;
    }

    private static int ToShownValue(CharacterStat stat, int value)
    {
        if (stat != CharacterStat.AttackSpeed)
        {
            return value;
        }

        return value == 0 ? UnknownAttackSpeed : AttackSpeedScale / value;
    }

    private static string ToAmountText(int current, int maximum)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{current} / {maximum}");
    }

    private static string ToText(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string ToSignedText(int value)
    {
        return value > 0 ? "+" + ToText(value) : MinusSign + ToText(-value);
    }

    private record StatLine(CharacterStat Stat, string TextKey);

    private record StatRow(StatLine Line, string TypeLineKey, Label Base, Label Bonus, Label Total,
        Button? SpendPointButton);
}
