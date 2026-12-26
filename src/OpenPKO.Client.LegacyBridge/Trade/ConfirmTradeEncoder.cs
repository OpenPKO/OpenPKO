using System;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Trade
{
    public static class ConfirmTradeEncoder
    {
        public static void Encode(ConfirmTradeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeValidate(TradeKindMapper.ToTradeType(command.Kind), command.PartnerId).Write(packet);
        }
    }
}
