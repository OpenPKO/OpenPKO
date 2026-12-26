using System;
using OpenPKO.Client.LegacyBridge.Quests;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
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
