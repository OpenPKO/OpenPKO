using System;
using OpenPKO.Client.LegacyBridge.Storage;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Bank
{
    public static class MoveBankItemEncoder
    {
        public static void Encode(MoveBankItemCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BankMoveRequest(command.WorldId, packetId, BankMoveMapper.ToBankMove(command.Move)).Write(packet);
        }
    }
}
