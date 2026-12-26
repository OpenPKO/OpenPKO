using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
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
