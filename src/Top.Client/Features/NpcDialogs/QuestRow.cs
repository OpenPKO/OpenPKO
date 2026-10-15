using Godot;
using Top.Client.Messages.NpcDialog.Data;

namespace Top.Client.Features.NpcDialogs;

public partial class QuestRow : NpcDialogRow
{
    [Export] public Panel Mark { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label StatusLabel { get; set; } = null!;

    public void ShowQuest(NpcDialogQuest quest, bool isEnabled)
    {
        var variations = quest.State switch
        {
            NpcDialogQuestState.Ready => new StateVariations(QuestRowStyle.ReadyStatus, QuestRowStyle.ReadyMark),
            NpcDialogQuestState.New => new StateVariations(QuestRowStyle.NewStatus, QuestRowStyle.NewMark),
            _ => new StateVariations(QuestRowStyle.InProgressStatus, QuestRowStyle.InProgressMark)
        };

        TitleLabel.Text = quest.Title;
        TitleLabel.ThemeTypeVariation = isEnabled ? QuestRowStyle.Title : QuestRowStyle.DisabledTitle;
        StatusLabel.ThemeTypeVariation = variations.Status;
        Mark.ThemeTypeVariation = variations.Mark;
        IsEnabled = isEnabled;
    }

    private record StateVariations(StringName Status, StringName Mark);
}
