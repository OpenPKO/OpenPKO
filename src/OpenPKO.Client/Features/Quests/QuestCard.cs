using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Quests;

public partial class QuestCard : PanelContainer
{
    private const string ExpandedChevron = "expand_more";

    private const string CollapsedChevron = "expand_less";

    private Localizer _localizer = null!;

    private bool _isActive;

    [Signal]
    public delegate void CollapseToggledEventHandler(int questId);

    [Signal]
    public delegate void OpenRequestedEventHandler(int questId);

    [Signal]
    public delegate void ObjectiveLinkClickedEventHandler(int questId, int objectiveIndex, int partIndex);

    [Export] public Button Strip { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label StatusLabel { get; set; } = null!;

    [Export] public Label ChevronLabel { get; set; } = null!;

    [Export] public Control Body { get; set; } = null!;

    [Export] public ObjectiveList Objectives { get; set; } = null!;

    [Export] public Control MeterFrame { get; set; } = null!;

    [Export] public PanelContainer MeterClip { get; set; } = null!;

    [Export] public ProgressBar Meter { get; set; } = null!;

    public int QuestId { get; private set; }

    public override void _Ready()
    {
        Strip.Pressed += () => EmitSignal(_isActive ? SignalName.CollapseToggled : SignalName.OpenRequested, QuestId);
        Objectives.LinkClicked += (objectiveIndex, partIndex) =>
            EmitSignal(SignalName.ObjectiveLinkClicked, QuestId, objectiveIndex, partIndex);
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

        if (questId != QuestId)
        {
            Objectives.StopFlashes();
        }

        _isActive = isActive;
        QuestId = questId;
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
        ChevronLabel.Visible = isActive;
        ChevronLabel.Text = isCollapsed ? CollapsedChevron : ExpandedChevron;
        Body.Visible = isActive && !isCollapsed;
        MeterFrame.Visible = isActive && !isCollapsed && counted.Count > 0;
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
