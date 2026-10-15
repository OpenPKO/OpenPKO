using System;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Quests.Data;
using Top.Client.Messages.Quests.Events;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class QuestLogDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new QuestLogListedEvent(MissionLog.Read(packet).Entries
                .Select(entry => new QuestLogEntry(entry.Id, QuestDetailsMapper.ToState(entry.State)))
                .ToList());
        }
    }
}
