using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Quests;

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
