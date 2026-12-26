using System;

namespace OpenPKO.Client.Messages.NpcDialog.Data
{
    public class NpcDialogQuest
    {
        public NpcDialogQuest(string title, NpcDialogQuestState state)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
            State = state;
        }

        public string Title { get; }

        public NpcDialogQuestState State { get; }
    }
}
