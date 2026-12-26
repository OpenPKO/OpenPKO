using System;
using Top.Client.Messages.NpcDialog.Commands;
using Top.Legacy.Protocol.Messages.Talk;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcDialog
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
