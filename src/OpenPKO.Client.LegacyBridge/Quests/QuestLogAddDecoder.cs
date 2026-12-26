using System;
using Top.Client.Messages;
using Top.Client.Messages.Quests.Events;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class QuestLogAddDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var add = MissionLogAdd.Read(packet);

            return new QuestLogAddedEvent(add.Id, QuestDetailsMapper.ToState(add.State));
        }
    }
}
