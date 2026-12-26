using System;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Messages.NpcDialog.Events
{
    public class QuestPageShownEvent : IServerEvent
    {
        public QuestPageShownEvent(uint npcId, NpcDialogQuestState state, string title, QuestDetails details)
        {
            NpcId = npcId;
            State = state;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Details = details ?? throw new ArgumentNullException(nameof(details));
        }

        public uint NpcId { get; }

        public NpcDialogQuestState State { get; }

        public string Title { get; }

        public QuestDetails Details { get; }
    }
}
