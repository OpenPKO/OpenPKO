using System;
using Top.Client.Messages.Quests.Commands;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class SyncQuestLogEncoder
    {
        public static void Encode(SyncQuestLogCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new MissionLogRequest().Write(packet);
        }
    }
}
