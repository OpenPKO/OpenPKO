using System;
using Top.Client.Messages;
using Top.Client.Messages.Quests.Events;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class QuestDetailsDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var info = MissionLogInfo.Read(packet);

            return new QuestDetailsShownEvent(info.Id, info.Name, QuestDetailsMapper.ToDetails(info.Content));
        }
    }
}
