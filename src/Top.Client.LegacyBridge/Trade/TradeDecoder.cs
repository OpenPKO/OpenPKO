using System;
using Top.Client.Messages;
using Top.Client.Messages.Trade.Events;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class TradeDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return packet.PeekUShort() switch
            {
                CharacterTradeRequestNotice.SubCommand => DecodeRequest(CharacterTradeRequestNotice.Read(packet)),
                CharacterTradePageNotice.SubCommand => DecodePage(CharacterTradePageNotice.Read(packet)),
                CharacterTradeCancelNotice.SubCommand =>
                    new TradeCancelledEvent(CharacterTradeCancelNotice.Read(packet).CancellerId),
                _ => null,
            };
        }

        private static TradeRequestedEvent? DecodeRequest(CharacterTradeRequestNotice notice)
        {
            return TradeKindMapper.ToKind(notice.Type) is { } kind
                ? new TradeRequestedEvent(kind, notice.RequesterId)
                : null;
        }

        private static TradeStartedEvent? DecodePage(CharacterTradePageNotice notice)
        {
            return TradeKindMapper.ToKind(notice.Type) is { } kind
                ? new TradeStartedEvent(kind, notice.RequesterId, notice.AcceptorId)
                : null;
        }
    }
}
