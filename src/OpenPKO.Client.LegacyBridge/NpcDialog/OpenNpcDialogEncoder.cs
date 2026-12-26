using System;
using Top.Client.Messages.NpcDialog.Commands;
using Top.Legacy.Protocol.Messages.Talk;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcDialog
{
    public static class OpenNpcDialogEncoder
    {
        private const byte FirstPage = 0;

        public static void Encode(OpenNpcDialogCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TalkPageRequest(command.NpcId, FirstPage).Write(packet);
        }
    }
}
