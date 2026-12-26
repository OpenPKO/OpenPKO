using System;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
{
    public static class SelectNpcDialogOptionEncoder
    {
        public static void Encode(SelectNpcDialogOptionCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new FunctionItemRequest(command.NpcId, command.PageId, command.OptionIndex).Write(packet);
        }
    }
}
