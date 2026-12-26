using System;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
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
