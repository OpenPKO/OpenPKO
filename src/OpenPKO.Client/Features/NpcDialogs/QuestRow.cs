using Godot;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Features.NpcDialogs;

public partial class QuestRow : NpcDialogRow
{
    [Export] public Panel Mark { get; set; } = null!;

    [Export] public Label PinMark { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label StatusLabel { get; set; } = null!;

    public void SetQuest(NpcDialogQuest quest, bool isEnabled)
    {
        var variations = quest.State switch
        {
            NpcDialogQuestState.Ready => new StateVariations(QuestRowStyle.ReadyStatus, QuestRowStyle.ReadyMark),
            NpcDialogQuestState.New => new StateVariations(QuestRowStyle.NewStatus, QuestRowStyle.NewMark),
            _ => new StateVariations(QuestRowStyle.InProgressStatus, QuestRowStyle.InProgressMark)
        };

        SetRow(quest.Title, variations, isEnabled);
        PinMark.Visible = false;
    }

    public void SetLoggedQuest(string title, QuestLogState state, bool isSelected, bool isPinned)
    {
        var variations = state switch
        {
            QuestLogState.Complete => new StateVariations(QuestRowStyle.ReadyStatus, QuestRowStyle.ReadyMark),
            QuestLogState.Failed => new StateVariations(QuestRowStyle.FailedStatus, QuestRowStyle.FailedMark),
            _ => new StateVariations(QuestRowStyle.InProgressStatus, QuestRowStyle.InProgressMark)
        };

        SetRow(title, variations, isEnabled: true);
        IsFocused = isSelected;
        PinMark.Visible = isPinned;
    }

    private void SetRow(string title, StateVariations variations, bool isEnabled)
    {
        TitleLabel.Text = title;
        TitleLabel.ThemeTypeVariation = isEnabled ? QuestRowStyle.Title : QuestRowStyle.DisabledTitle;
        StatusLabel.ThemeTypeVariation = variations.Status;
        Mark.ThemeTypeVariation = variations.Mark;
        IsEnabled = isEnabled;
    }

    private record StateVariations(StringName Status, StringName Mark);
}
