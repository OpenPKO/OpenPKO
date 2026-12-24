using System;
using Top.Client.Messages.Bank.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Bank
{
    public static class CloseBankEncoder
    {
        public static void Encode(CloseBankCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CloseBankRequest(command.WorldId, packetId).Write(packet);
        }
    }
}
