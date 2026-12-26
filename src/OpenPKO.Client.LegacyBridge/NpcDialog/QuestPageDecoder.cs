using System;
using Top.Client.LegacyBridge.Quests;
using Top.Client.Messages;
using Top.Client.Messages.NpcDialog.Data;
using Top.Client.Messages.NpcDialog.Events;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcDialog
{
    public static class QuestPageDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var page = MissionPage.Read(packet);
            var state = page.Command switch
            {
                MissionPage.Accept => NpcDialogQuestState.New,
                MissionPage.Delivery => NpcDialogQuestState.Ready,
                _ => NpcDialogQuestState.InProgress
            };

            return new QuestPageShownEvent(page.NpcId, state, page.Name, QuestDetailsMapper.ToDetails(page.Content));
        }
    }
}
