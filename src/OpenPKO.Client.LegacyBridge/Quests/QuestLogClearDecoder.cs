using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
{
    public static class QuestLogClearDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new QuestLogRemovedEvent(MissionLogClear.Read(packet).Id);
        }
    }
}
