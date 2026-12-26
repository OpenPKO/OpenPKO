using System;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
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
