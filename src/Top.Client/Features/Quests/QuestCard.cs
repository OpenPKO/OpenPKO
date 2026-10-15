using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Messages.Quests.Data;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Quests;

public partial class QuestCard : PanelContainer
{
    private const string ExpandedChevron = "expand_more";

    private const string CollapsedChevron = "expand_less";

    private Localizer _localizer = null!;

    private int _questId;

    [Signal]
    public delegate void CollapseToggledEventHandler(int questId);

    [Export] public Button Strip { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label StatusLabel { get; set; } = null!;

    [Export] public Label ChevronLabel { get; set; } = null!;

    [Export] public Control Body { get; set; } = null!;

    [Export] public ObjectiveList Objectives { get; set; } = null!;

    [Export] public ProgressBar Meter { get; set; } = null!;

    public override void _Ready()
    {
        Strip.Pressed += () => EmitSignal(SignalName.CollapseToggled, _questId);
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        Objectives.Setup(localizer);
    }

    public void SetQuest(int questId, string title, QuestLogState state, IReadOnlyList<ObjectiveLine> lines,
        bool isCollapsed)
    {
        var isActive = state == QuestLogState.InProgress;
        var counted = lines.Where(line => line.IsCounted).ToList();

        _questId = questId;
        TitleLabel.Text = title;
        ThemeTypeVariation = state switch
        {
            QuestLogState.Complete => QuestCardStyle.CompletedCard,
            QuestLogState.Failed => QuestCardStyle.FailedCard,
            _ => QuestCardStyle.Card
        };
        TitleLabel.ThemeTypeVariation = state switch
        {
            QuestLogState.Complete => QuestCardStyle.CompletedTitle,
            QuestLogState.Failed => QuestCardStyle.FailedTitle,
            _ => QuestCardStyle.Title
        };
        StatusLabel.ThemeTypeVariation = state == QuestLogState.Failed
            ? QuestCardStyle.FailedStatus
            : QuestCardStyle.CompletedStatus;
        StatusLabel.Text = _localizer.Text(QuestStateText.Map(state));
        StatusLabel.Visible = !isActive;
        Strip.ThemeTypeVariation = isActive ? QuestCardStyle.Strip : QuestCardStyle.EndedStrip;
        Strip.Disabled = !isActive;
        Strip.FocusMode = isActive ? FocusModeEnum.All : FocusModeEnum.None;
        ChevronLabel.Visible = isActive;
        ChevronLabel.Text = isCollapsed ? CollapsedChevron : ExpandedChevron;
        Body.Visible = isActive && !isCollapsed;
        Meter.Visible = isActive && !isCollapsed && counted.Count > 0;
        Meter.Value = counted.Count > 0 ? counted.Average(Progress) : 0.0;

        if (Body.Visible)
        {
            Objectives.SetObjectives(lines, isProgressHidden: false);
        }
    }

    public void FlashObjective(int objectiveIndex)
    {
        Objectives.Flash(objectiveIndex);
    }

    private static double Progress(ObjectiveLine line)
    {
        return line.Count > 0 ? Mathf.Min(1.0, (double)line.CurrentCount / line.Count) : 1.0;
    }
}
