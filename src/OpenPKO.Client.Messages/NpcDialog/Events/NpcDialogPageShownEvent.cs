using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.NpcDialog.Data;

namespace OpenPKO.Client.Messages.NpcDialog.Events
{
    public class NpcDialogPageShownEvent : IServerEvent
    {
        public NpcDialogPageShownEvent(uint npcId, byte pageId, string text, IReadOnlyList<string> options,
            IReadOnlyList<NpcDialogQuest> quests)
        {
            NpcId = npcId;
            PageId = pageId;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            Quests = quests ?? throw new ArgumentNullException(nameof(quests));
        }

        public uint NpcId { get; }

        public byte PageId { get; }

        public string Text { get; }

        public IReadOnlyList<string> Options { get; }

        public IReadOnlyList<NpcDialogQuest> Quests { get; }
    }
}
