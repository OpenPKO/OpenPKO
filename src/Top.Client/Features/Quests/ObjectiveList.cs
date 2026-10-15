using System.Collections.Generic;
using System.Globalization;
using Godot;
using Top.Client.Features.NpcDialogs;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Quests;

public partial class ObjectiveList : VBoxContainer
{
    private const float DoneAlpha = 0.5f;

    private const double FlashSeconds = 1.2;

    private const int RowSeparation = 6;

    private readonly List<Label?> _countLabels = [];

    private Localizer _localizer = null!;

    [Export] public PackedScene QuestTextScene { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void SetObjectives(IReadOnlyList<ObjectiveLine> lines, bool isProgressHidden)
    {
        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        _countLabels.Clear();

        foreach (var line in lines)
        {
            if (line.IsCounted)
            {
                AddCountedRow(line, isProgressHidden);
            }
            else
            {
                AddTextRow(line);
            }
        }
    }

    public void Flash(int index)
    {
        if (index < 0 || index >= _countLabels.Count || _countLabels[index] is not { } count)
        {
            return;
        }

        var normal = count.GetThemeColor("font_color");
        var flash = count.GetThemeColor(ObjectiveListStyle.FlashColorName);
        var tween = count.CreateTween();

        tween.TweenMethod(Callable.From<Color>(color => count.AddThemeColorOverride("font_color", color)), flash,
            normal, FlashSeconds);
        tween.TweenCallback(Callable.From(() => count.RemoveThemeColorOverride("font_color")));
    }

    private void AddCountedRow(ObjectiveLine line, bool isProgressHidden)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var name = new Label
        {
            Text = _localizer.Text(line.Name!),
            ThemeTypeVariation = ObjectiveListStyle.Name,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        var count = new Label
        {
            Text = isProgressHidden
                ? _localizer.Text("quest.objective.need",
                    new Dictionary<string, object> { ["count"] = line.Count })
                : string.Create(CultureInfo.InvariantCulture, $"{line.CurrentCount}/{line.Count}"),
            ThemeTypeVariation = ObjectiveListStyle.Count,
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };

        row.AddThemeConstantOverride("separation", RowSeparation);
        row.AddChild(name);
        row.AddChild(count);
        row.Modulate = new Color(Colors.White, line.IsDone && !isProgressHidden ? DoneAlpha : 1f);
        AddChild(row);
        _countLabels.Add(count);
    }

    private void AddTextRow(ObjectiveLine line)
    {
        var text = QuestTextScene.Instantiate<QuestText>();

        text.ThemeTypeVariation = ObjectiveListStyle.Text;
        AddChild(text);
        text.ShowParts(MarkupParser.Parse(line.Markup));
        _countLabels.Add(null);
    }
}
