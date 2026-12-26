using Top.Client.Messages.Trade.Data;
using Top.Legacy.Protocol.Messages.CharacterTrade;

namespace Top.Client.LegacyBridge.Trade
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
