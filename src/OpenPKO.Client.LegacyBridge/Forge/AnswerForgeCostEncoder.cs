using System;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Forge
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
