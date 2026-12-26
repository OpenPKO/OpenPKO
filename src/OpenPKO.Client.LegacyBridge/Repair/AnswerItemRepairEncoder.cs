using System;
using OpenPKO.Client.Messages.Repair.Commands;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Repair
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
