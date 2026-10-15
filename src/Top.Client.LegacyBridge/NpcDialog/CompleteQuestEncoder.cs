using System;
using Top.Client.Messages.NpcDialog.Commands;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcDialog
{
    public static class CompleteQuestEncoder
    {
        private const byte NoParameter = 0;

        public static void Encode(CompleteQuestCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new MissionPageRequest(command.NpcId, MissionPage.Delivery, command.RewardIndex, NoParameter).Write(packet);
        }
    }
}
