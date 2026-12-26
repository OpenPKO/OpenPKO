using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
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
