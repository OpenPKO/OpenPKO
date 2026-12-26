using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Quests;

public partial class ObjectiveList : VBoxContainer
{
    private const float DoneAlpha = 0.5f;

    private const double FlashSeconds = 1.2;

    private const int RowSeparation = 6;

    private const float FlashHorizontalOverhang = 4f;

    private const float FlashVerticalOverhang = 1f;

    private static readonly StringName FontColorName = "font_color";

    private readonly List<Label?> _countLabels = [];

    private readonly Dictionary<int, float> _flashWeights = [];

    private readonly Dictionary<int, Tween> _flashTweens = [];

    private Localizer _localizer = null!;

    [Signal]
    public delegate void LinkClickedEventHandler(int objectiveIndex, int partIndex);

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

        for (var objectiveIndex = 0; objectiveIndex < lines.Count; objectiveIndex++)
        {
            if (lines[objectiveIndex].IsCounted)
            {
                AddCountedRow(lines[objectiveIndex], isProgressHidden);
            }
            else
            {
                AddTextRow(lines[objectiveIndex], objectiveIndex);
            }
        }

        foreach (var index in _flashWeights.Keys.ToList())
        {
            if (CountLabelAt(index) == null)
            {
                StopFlash(index);
            }
            else
            {
                ShowFlash(index, _flashWeights[index]);
            }
        }
    }

    public void Flash(int index)
    {
        if (CountLabelAt(index) == null)
        {
            return;
        }

        if (_flashTweens.Remove(index, out var running))
        {
            running.Kill();
        }

        ShowFlash(index, 1f);

        var tween = CreateTween();

        tween.TweenMethod(Callable.From<float>(weight => ShowFlash(index, weight)), 1f, 0f, FlashSeconds);
        tween.TweenCallback(Callable.From(() => StopFlash(index)));
        _flashTweens[index] = tween;
    }

    public void StopFlashes()
    {
        foreach (var index in _flashWeights.Keys.Concat(_flashTweens.Keys).Distinct().ToList())
        {
            StopFlash(index);
        }
    }

    public override void _Draw()
    {
        var background = GetThemeColor(ObjectiveListStyle.FlashBackgroundColorName);

        foreach (var (index, weight) in _flashWeights)
        {
            if (index >= GetChildCount() || GetChild(index) is not Control row)
            {
                continue;
            }

            var rect = row.GetRect().GrowIndividual(FlashHorizontalOverhang, FlashVerticalOverhang,
                FlashHorizontalOverhang, FlashVerticalOverhang);
            var clear = new Color(background, 0f);
            var end = new Color(background, background.A * weight);

            DrawPolygon(
                [rect.Position, new Vector2(rect.End.X, rect.Position.Y), rect.End, new Vector2(rect.Position.X, rect.End.Y)],
                [clear, end, end, clear]);
        }
    }

    private Label? CountLabelAt(int index)
    {
        return index >= 0 && index < _countLabels.Count ? _countLabels[index] : null;
    }

    private void ShowFlash(int index, float weight)
    {
        _flashWeights[index] = weight;

        if (CountLabelAt(index) is { } count)
        {
            count.RemoveThemeColorOverride(FontColorName);
            count.AddThemeColorOverride(FontColorName,
                count.GetThemeColor(FontColorName).Lerp(count.GetThemeColor(ObjectiveListStyle.FlashColorName), weight));
        }

        QueueRedraw();
    }

    private void StopFlash(int index)
    {
        if (_flashTweens.Remove(index, out var tween))
        {
            tween.Kill();
        }

        _flashWeights.Remove(index);
        CountLabelAt(index)?.RemoveThemeColorOverride(FontColorName);
        QueueRedraw();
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

    private void AddTextRow(ObjectiveLine line, int objectiveIndex)
    {
        var text = QuestTextScene.Instantiate<QuestText>();

        text.ThemeTypeVariation = ObjectiveListStyle.Text;
        text.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, objectiveIndex, partIndex);
        AddChild(text);
        text.SetParts(MarkupParser.Parse(line.Markup));
        _countLabels.Add(null);
    }
}
