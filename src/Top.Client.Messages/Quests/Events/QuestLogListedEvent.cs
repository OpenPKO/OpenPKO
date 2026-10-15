using System;
using System.Collections.Generic;
using Top.Client.Messages.Quests.Data;

namespace Top.Client.Messages.Quests.Events
{
    public class QuestLogListedEvent : IServerEvent
    {
        public QuestLogListedEvent(IReadOnlyList<QuestLogEntry> entries)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));
        }

        public IReadOnlyList<QuestLogEntry> Entries { get; }
    }
}
