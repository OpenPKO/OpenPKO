using Top.Client.Messages.Quests.Data;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Quests;

public static class QuestStateText
{
    public static LocalizedText Map(QuestLogState state)
    {
        return state switch
        {
            QuestLogState.Complete => new LocalizedText("quest.state.complete"),
            QuestLogState.Failed => new LocalizedText("quest.state.failed"),
            _ => new LocalizedText("quest.state.in-progress")
        };
    }
}
