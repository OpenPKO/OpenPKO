using System;
using System.Collections.Generic;
using Top.Client.LegacyBridge.Inventory;
using Top.Client.Messages;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Trade.Events;
using Top.Contracts;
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
                CharacterTradeItemNotice.SubCommand => DecodeItem(CharacterTradeItemNotice.Read(packet)),
                CharacterTradeMoneyNotice.SubCommand => DecodeMoney(CharacterTradeMoneyNotice.Read(packet)),
                CharacterTradeValidateDataNotice.SubCommand =>
                    new TradeLockedEvent(CharacterTradeValidateDataNotice.Read(packet).CharacterId),
                CharacterTradeValidateNotice.SubCommand =>
                    new TradeConfirmedEvent(CharacterTradeValidateNotice.Read(packet).CharacterId),
                CharacterTradeResultNotice.SubCommand =>
                    new TradeFinishedEvent(CharacterTradeResultNotice.Read(packet).IsSuccess),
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

        private static IServerEvent DecodeItem(CharacterTradeItemNotice notice)
        {
            if (notice.Operation == CharacterTradeOperation.ItemToBag)
            {
                return new TradeItemRemovedEvent(notice.CharacterId, notice.TradeSlot, notice.BagSlot);
            }

            var item = notice.Item != null
                ? BagSyncMapper.ToBagItem(notice.Item)!
                : new BagItem(notice.ItemId, 0, notice.Count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
                    new Dictionary<CharacterStat, float>());

            return new TradeItemAddedEvent(notice.CharacterId, notice.TradeSlot, notice.BagSlot, item);
        }

        private static TradeGoldChangedEvent? DecodeMoney(CharacterTradeMoneyNotice notice)
        {
            return notice.Currency == CharacterTradeCurrency.Gold
                ? new TradeGoldChangedEvent(notice.CharacterId, notice.Amount)
                : null;
        }
    }
}
