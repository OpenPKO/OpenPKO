using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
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
