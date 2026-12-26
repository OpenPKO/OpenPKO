using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Messages.Quests.Events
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
