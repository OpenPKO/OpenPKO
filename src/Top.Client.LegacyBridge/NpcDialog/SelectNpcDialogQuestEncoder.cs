using System;
using Top.Client.Messages.NpcDialog.Commands;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcDialog
{
    public static class SelectNpcDialogQuestEncoder
    {
        public static void Encode(SelectNpcDialogQuestCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new MissionSelectRequest(command.NpcId, command.QuestIndex).Write(packet);
        }
    }
}
