using System;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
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
