using System;
using Top.Client.LegacyBridge.Storage;
using Top.Client.Messages.Bank.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Bank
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
