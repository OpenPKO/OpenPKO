using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public partial class ClassTree : Control
{
    private const float RootColumnWidth = 178f;

    private const float FirstColumnWidth = 222f;

    private const float RootLineWidth = 150f;

    private const float AdvancedColumnWidth = 226f;

    private const float HeaderGap = 8f;

    private const float BodyGap = 6f;

    private const float BranchRowPadding = 10f;

    private const float AdvancedRowPadding = 1f;

    private const float BranchTickWidth = 14f;

    private const float BranchTickGap = 10f;

    private const float LineGap = 2f;

    private const float NameLineGap = 12f;

    private const float SingleTickWidth = 16f;

    private const float ForkTickWidth = 12f;

    private const float ForkTickLeft = 4f;

    private const float AdvancedNameGap = 10f;

    private const float LineWidth = 2f;

    private const float DotLength = 2f;

    private readonly List<BranchRow> _rows = [];

    private Label _rootLevel = null!;

    private Label _firstLevel = null!;

    private Label _advancedLevel = null!;

    private Label _rootName = null!;

    public override void _Ready()
    {
        ThemeTypeVariation = ClassTreeStyle.ClassTree;
        MouseFilter = MouseFilterEnum.Ignore;

        _rootLevel = AddLabel(ClassTreeStyle.Level);
        _firstLevel = AddLabel(ClassTreeStyle.Level);
        _advancedLevel = AddLabel(ClassTreeStyle.Level);
        _rootName = AddLabel(ClassTreeStyle.Root);
    }

    public void ShowTree(ClassTreeText text, IReadOnlyList<ClassTreeBranch> branches)
    {
        _rootLevel.Text = text.RootLevel;
        _firstLevel.Text = text.FirstLevel;
        _advancedLevel.Text = text.AdvancedLevel;
        _rootName.Text = text.RootName;

        foreach (var row in _rows)
        {
            row.Branch.QueueFree();

            foreach (var advanced in row.Advanced)
            {
                advanced.QueueFree();
            }
        }

        _rows.Clear();

        foreach (var branch in branches)
        {
            _rows.Add(new BranchRow(AddLabel(ClassTreeStyle.Branch, branch.Name),
                branch.AdvancedNames.Select(name => AddLabel(ClassTreeStyle.Advanced, name)).ToList()));
        }

        Arrange();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized || what == NotificationThemeChanged)
        {
            Arrange();
        }
    }

    public override void _Draw()
    {
        if (_rows.Count == 0)
        {
            return;
        }

        var headerLine = GetThemeColor(ClassTreeStyle.HeaderLineColorName);
        var branchLine = GetThemeColor(ClassTreeStyle.BranchLineColorName);
        var advancedLine = GetThemeColor(ClassTreeStyle.AdvancedLineColorName);
        var headerBottom = MeasureHeaderBottom();

        DrawLine(new Vector2(0f, headerBottom), new Vector2(Size.X, headerBottom), headerLine, 1f);

        var branchX = RootLineWidth;
        var rootY = Middle(_rootName);

        var tickEnd = branchX + LineWidth + LineGap + BranchTickWidth;

        if (_rows.Count == 1)
        {
            DrawDots(new Vector2(_rootName.Position.X + _rootName.Size.X + BranchTickGap, rootY),
                new Vector2(tickEnd, rootY), branchLine);
        }
        else
        {
            DrawDots(new Vector2(_rootName.Position.X + _rootName.Size.X + BranchTickGap, rootY),
                new Vector2(branchX - LineGap, rootY), branchLine);
            DrawDots(new Vector2(branchX + (LineWidth / 2f), Middle(_rows[0].Branch)),
                new Vector2(branchX + (LineWidth / 2f), Middle(_rows[^1].Branch)), branchLine);
        }

        var advancedX = Size.X - AdvancedColumnWidth;

        foreach (var row in _rows)
        {
            var y = Middle(row.Branch);

            if (_rows.Count > 1)
            {
                DrawDots(new Vector2(branchX + LineWidth + LineGap, y), new Vector2(tickEnd, y), branchLine);
            }
            DrawDots(new Vector2(row.Branch.Position.X + row.Branch.Size.X + NameLineGap, y),
                new Vector2(advancedX - LineGap, y), advancedLine);

            if (row.Advanced.Count > 1)
            {
                DrawDots(new Vector2(advancedX + (LineWidth / 2f), Middle(row.Advanced[0])),
                    new Vector2(advancedX + (LineWidth / 2f), Middle(row.Advanced[^1])), advancedLine);
            }

            foreach (var advanced in row.Advanced)
            {
                var tickLeft = row.Advanced.Count > 1 ? advancedX + ForkTickLeft : advancedX;
                var tickWidth = row.Advanced.Count > 1 ? ForkTickWidth : SingleTickWidth;
                var advancedY = Middle(advanced);

                DrawDots(new Vector2(tickLeft, advancedY), new Vector2(tickLeft + tickWidth, advancedY),
                    advancedLine);
            }
        }
    }

    private void Arrange()
    {
        if (_rootName == null)
        {
            return;
        }

        var headerHeight = new[] { _rootLevel, _firstLevel, _advancedLevel }
            .Max(label => label.GetCombinedMinimumSize().Y);

        Place(_rootLevel, 0f, 0f);
        Place(_firstLevel, RootColumnWidth, 0f);
        Place(_advancedLevel, RootColumnWidth + FirstColumnWidth, 0f);

        var top = headerHeight + HeaderGap + 1f + BodyGap;
        var branchLeft = RootLineWidth + LineWidth + LineGap + BranchTickWidth + BranchTickGap;
        var advancedLeft = Size.X - AdvancedColumnWidth;
        var y = top;

        foreach (var row in _rows)
        {
            var advancedHeights = row.Advanced
                .Select(label => label.GetCombinedMinimumSize().Y + (AdvancedRowPadding * 2f)).ToList();
            var advancedHeight = advancedHeights.Sum();
            var branchHeight = row.Branch.GetCombinedMinimumSize().Y;
            var rowHeight = Mathf.Max(branchHeight, advancedHeight) + (BranchRowPadding * 2f);
            var advancedTop = y + ((rowHeight - advancedHeight) / 2f);

            Place(row.Branch, branchLeft, y + ((rowHeight - branchHeight) / 2f));

            for (var index = 0; index < row.Advanced.Count; index++)
            {
                var tick = row.Advanced.Count > 1 ? ForkTickLeft + ForkTickWidth : SingleTickWidth;

                Place(row.Advanced[index], advancedLeft + tick + AdvancedNameGap, advancedTop + AdvancedRowPadding);
                advancedTop += advancedHeights[index];
            }

            y += rowHeight;
        }

        var rootHeight = _rootName.GetCombinedMinimumSize().Y;
        var bodyMiddle = _rows.Count > 0 ? (top + y) / 2f : top + (rootHeight / 2f);

        Place(_rootName, 0f, bodyMiddle - (rootHeight / 2f));

        CustomMinimumSize = new Vector2(CustomMinimumSize.X, Mathf.Max(y, top + rootHeight));

        QueueRedraw();
    }

    private float MeasureHeaderBottom()
    {
        return new[] { _rootLevel, _firstLevel, _advancedLevel }.Max(label => label.Size.Y) + HeaderGap;
    }

    private void DrawDots(Vector2 from, Vector2 to, Color color)
    {
        if (from.DistanceTo(to) < DotLength)
        {
            return;
        }

        DrawDashedLine(from, to, color, LineWidth, DotLength, aligned: true);
    }

    private Label AddLabel(StringName variation, string text = "")
    {
        var label = new Label
        {
            ThemeTypeVariation = variation,
            Text = text,
            MouseFilter = MouseFilterEnum.Ignore,
        };

        AddChild(label);

        return label;
    }

    private static void Place(Control control, float left, float top)
    {
        control.Position = new Vector2(left, top);
        control.Size = control.GetCombinedMinimumSize();
    }

    private static float Middle(Control control)
    {
        return control.Position.Y + (control.Size.Y / 2f);
    }

    private record BranchRow(Label Branch, List<Label> Advanced);
}

public record ClassTreeText(string RootName, string RootLevel, string FirstLevel, string AdvancedLevel);

public record ClassTreeBranch(string Name, IReadOnlyList<string> AdvancedNames);
