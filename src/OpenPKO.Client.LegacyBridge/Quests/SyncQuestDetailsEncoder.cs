using System;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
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
