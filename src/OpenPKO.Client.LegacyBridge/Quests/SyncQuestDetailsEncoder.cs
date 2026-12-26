using System;
using Top.Client.Messages.Quests.Commands;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class SyncQuestDetailsEncoder
    {
        public static void Encode(SyncQuestDetailsCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new MissionLogInfoRequest((ushort)command.QuestId).Write(packet);
        }
    }
}
