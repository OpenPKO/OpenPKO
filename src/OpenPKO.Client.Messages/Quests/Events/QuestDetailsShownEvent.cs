using System;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Messages.Quests.Events
{
    public class QuestDetailsShownEvent : IServerEvent
    {
        public QuestDetailsShownEvent(int questId, string title, QuestDetails details)
        {
            QuestId = questId;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Details = details ?? throw new ArgumentNullException(nameof(details));
        }

        public int QuestId { get; }

        public string Title { get; }

        public QuestDetails Details { get; }
    }
}
