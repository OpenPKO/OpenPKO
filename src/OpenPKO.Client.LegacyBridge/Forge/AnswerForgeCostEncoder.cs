using System;
using Top.Client.Messages.Forge.Commands;
using Top.Legacy.Protocol.Messages.Forge;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Forge
{
    public static class AnswerForgeCostEncoder
    {
        public static void Encode(AnswerForgeCostCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemForgeAnswerRequest(command.IsAccepted).Write(packet);
        }
    }
}
