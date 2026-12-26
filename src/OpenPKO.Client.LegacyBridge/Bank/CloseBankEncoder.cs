using System;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Bank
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
