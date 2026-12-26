using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
{
    public static class FunctionPageDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var page = FunctionPage.Read(packet);
            var quests = page.Quests.Select(quest => new NpcDialogQuest(quest.Title, MapQuestState(quest.State)))
                .ToList();

            return new NpcDialogPageShownEvent(page.NpcId, page.Page, page.Text, page.Options, quests);
        }

        private static NpcDialogQuestState MapQuestState(byte state)
        {
            return state switch
            {
                FunctionPageQuest.Delivery => NpcDialogQuestState.Ready,
                FunctionPageQuest.Accept => NpcDialogQuestState.New,
                _ => NpcDialogQuestState.InProgress
            };
        }
    }
}
