using System;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Trade
{
    public static class AcceptTradeEncoder
    {
        public static void Encode(AcceptTradeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeAccept(TradeKindMapper.ToTradeType(command.Kind), command.RequesterId).Write(packet);
        }
    }
}
