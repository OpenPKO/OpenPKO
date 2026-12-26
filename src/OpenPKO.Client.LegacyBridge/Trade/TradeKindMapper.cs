using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;

namespace OpenPKO.Client.LegacyBridge.Trade
{
    public static class TradeKindMapper
    {
        public static byte ToTradeType(TradeKind kind)
        {
            return kind == TradeKind.Ship ? CharacterTradeType.Boat : CharacterTradeType.Character;
        }

        public static TradeKind? ToKind(byte tradeType)
        {
            return tradeType switch
            {
                CharacterTradeType.Character => TradeKind.Character,
                CharacterTradeType.Boat => TradeKind.Ship,
                _ => null,
            };
        }
    }
}
