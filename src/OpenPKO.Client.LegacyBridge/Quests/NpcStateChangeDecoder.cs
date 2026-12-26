using System;
using Top.Client.Messages;
using Top.Client.Messages.Quests.Events;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class NpcStateChangeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var change = NpcStateChange.Read(packet);

            return new NpcQuestMarkChangedEvent(change.NpcId, NpcQuestMarkMapper.ToQuestMark(change.NpcState));
        }
    }
}
