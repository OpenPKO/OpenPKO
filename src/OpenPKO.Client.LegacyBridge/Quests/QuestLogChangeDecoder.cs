using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
{
    public static class QuestLogChangeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var change = MissionLogChange.Read(packet);

            return new QuestLogStateChangedEvent(change.Id, QuestDetailsMapper.ToState(change.State));
        }
    }
}
