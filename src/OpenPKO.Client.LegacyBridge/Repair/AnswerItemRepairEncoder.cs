using System;
using Top.Client.Messages.Repair.Commands;
using Top.Legacy.Protocol.Messages.Repair;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Repair
{
    public static class AnswerItemRepairEncoder
    {
        public static void Encode(AnswerItemRepairCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemRepairAnswerRequest(command.IsAccepted).Write(packet);
        }
    }
}
