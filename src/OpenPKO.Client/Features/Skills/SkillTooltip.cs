using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public partial class SkillTooltip : PanelContainer
{
    private const float CellGap = 8f;

    private const float LowerScreenShare = 0.55f;

    private const float SectionGap = Spacing.Space8;

    private const float FirstRowGap = Spacing.Space4;

    private const int TextWidth = 266;

    private const int RowSeparation = Spacing.Space20;

    private readonly List<Control> _sections = [];

    private Localizer _localizer = null!;

    private Rect2 _cell;

    [Export] public Container Lines { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label CategoryLabel { get; set; } = null!;

    private int LineGap => Lines.GetThemeConstant("separation");

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void _Ready()
    {
        MinimumSizeChanged += PlaceBesideCell;
    }

    public void ShowSkill(SkillEntry entry, BagSkill skill, int job, bool isOnShip, Rect2 cell,
        bool isToggledOn = false)
    {
        var topLevel = SkillBag.FindTopLevel(entry, job);

        ClearSections();

        NameLabel.Text = entry.Name;
        LevelLabel.Text = topLevel == null
            ? _localizer.Text("skill-tooltip.level", new Dictionary<string, object> { ["level"] = skill.Level })
            : _localizer.Text("skill-tooltip.level.top",
                new Dictionary<string, object> { ["level"] = skill.Level, ["top"] = topLevel.Value });

        var (categoryKey, isWrongForm) = CategoryOf(entry, isOnShip);

        CategoryLabel.Text = _localizer.Text(categoryKey);
        CategoryLabel.ThemeTypeVariation = isWrongForm ? ItemTooltipStyle.UnmetRequirementTypeLine : ItemTooltipStyle.TypeLine;

        if (entry.Type != SkillType.Passive)
        {
            AddRows(entry, skill);
        }

        AddText("skill-tooltip.description", entry.Hint.Description);
        AddText("skill-tooltip.effect", entry.Hint.Effect);
        AddText("skill-tooltip.consume", entry.Hint.Cost);

        if (isToggledOn)
        {
            AddGap(SectionGap);
            AddSection(BuildLabel(_localizer.Text("skill-tooltip.toggled-on"), ItemTooltipStyle.DescriptionText,
                SizeFlags.ExpandFill));
        }

        _cell = cell;
        Show();
        PlaceBesideCell();
    }

    private static Category CategoryOf(SkillEntry entry, bool isOnShip)
    {
        return entry.Category switch
        {
            SkillCategory.LandLife => new Category("skill-tooltip.category.land-life", isOnShip),
            SkillCategory.Fight when entry.Type != SkillType.Active => new Category("skill-tooltip.category.passive", false),
            SkillCategory.Fight when entry.IsShipSkill => new Category("skill-tooltip.category.sea-battle", !isOnShip),
            SkillCategory.Fight => new Category("skill-tooltip.category.land-battle", isOnShip),
            SkillCategory.Sail => new Category("skill-tooltip.category.navigation", false),
            _ => new Category("skill-tooltip.category.sea-life", !isOnShip),
        };
    }

    private void AddRows(SkillEntry entry, BagSkill skill)
    {
        var rows = new List<Row>();

        if (skill.SpCost != 0)
        {
            rows.Add(new Row("skill-tooltip.sp", skill.SpCost.ToString(CultureInfo.InvariantCulture)));
        }

        if (skill.EnduranceCost != 0)
        {
            rows.Add(new Row("skill-tooltip.endurance", skill.EnduranceCost.ToString(CultureInfo.InvariantCulture)));
        }

        if (skill.EnergyCost != 0)
        {
            rows.Add(new Row("skill-tooltip.energy", skill.EnergyCost.ToString(CultureInfo.InvariantCulture)));
        }

        if (skill.Cooldown != 0f)
        {
            rows.Add(new Row("skill-tooltip.cooldown", _localizer.Text("skill-tooltip.seconds",
                new Dictionary<string, object> { ["seconds"] = skill.Cooldown })));
        }

        if (entry.Target.Distance != 0f)
        {
            rows.Add(new Row("skill-tooltip.range", _localizer.Text("skill-tooltip.metres",
                new Dictionary<string, object> { ["metres"] = entry.Target.Distance })));
        }

        var area = AreaText(skill.Area);

        if (area != null)
        {
            rows.Add(new Row("skill-tooltip.area", area));
        }

        if (rows.Count > 0)
        {
            AddGap(FirstRowGap);
        }

        foreach (var (key, value) in rows)
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

            row.AddThemeConstantOverride("separation", RowSeparation);
            row.AddChild(BuildLabel(_localizer.Text(key), ItemTooltipStyle.Text, SizeFlags.ExpandFill));
            row.AddChild(BuildLabel(value, ItemTooltipStyle.Text, SizeFlags.ShrinkEnd));
            AddSection(row);
        }
    }

    private string? AreaText(CastArea area)
    {
        return area.Shape switch
        {
            AreaShape.Line => _localizer.Text("skill-tooltip.area.line",
                new Dictionary<string, object> { ["length"] = area.Length, ["width"] = area.Width * 2f }),
            AreaShape.Fan => _localizer.Text("skill-tooltip.area.fan",
                new Dictionary<string, object> { ["radius"] = area.Radius, ["angle"] = area.Angle }),
            AreaShape.Square => _localizer.Text("skill-tooltip.area.square",
                new Dictionary<string, object> { ["side"] = area.HalfSide * 2f }),
            AreaShape.Circle => _localizer.Text("skill-tooltip.area.circle",
                new Dictionary<string, object> { ["radius"] = area.Radius }),
            _ => null,
        };
    }

    private void AddText(string headingKey, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        AddGap(SectionGap);
        AddSection(BuildLabel(_localizer.Text(headingKey), ItemTooltipStyle.LabelText, SizeFlags.ExpandFill));

        var label = BuildLabel(text, ItemTooltipStyle.DescriptionText, SizeFlags.ExpandFill);

        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(TextWidth, 0f);
        AddSection(label);
    }

    private static Label BuildLabel(string text, StringName variation, SizeFlags horizontal)
    {
        return new Label
        {
            Text = text, ThemeTypeVariation = variation, MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = horizontal,
        };
    }

    private void AddGap(float gap)
    {
        AddSection(new Control
        {
            CustomMinimumSize = new Vector2(0f, gap - LineGap * 2f), MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    private void AddSection(Control section)
    {
        Lines.AddChild(section);
        _sections.Add(section);
    }

    private void ClearSections()
    {
        foreach (var section in _sections)
        {
            Lines.RemoveChild(section);
            section.QueueFree();
        }

        _sections.Clear();
    }

    private void PlaceBesideCell()
    {
        if (!Visible)
        {
            return;
        }

        ResetSize();

        var screen = GetViewportRect().Size;
        var x = _cell.End.X + CellGap + Size.X <= screen.X ? _cell.End.X + CellGap : _cell.Position.X - CellGap - Size.X;
        var y = _cell.Position.Y > screen.Y * LowerScreenShare ? _cell.End.Y - Size.Y : _cell.Position.Y;

        GlobalPosition = new Vector2(Mathf.Max(x, 0f), Mathf.Clamp(y, 0f, Mathf.Max(screen.Y - Size.Y, 0f)));
    }

    private record Category(string Key, bool IsWrongForm);

    private record Row(string Key, string Value);
}
