using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradePage
    {
        public const byte SaleType = 0;

        public const byte BuyType = 1;

        public const byte GoodsType = 2;

        public const byte WeaponPage = 0;

        public const byte DefencePage = 1;

        public const byte OtherPage = 2;

        public const byte SynthesisPage = 3;

        public const ushort NoItem = ushort.MaxValue;

        public const int MaximumItemCount = 120;

        public TradePage(uint npcId, byte tradeType, uint parameter, IReadOnlyList<TradePageItems> pages)
        {
            NpcId = npcId;
            TradeType = tradeType;
            Parameter = parameter;
            Pages = pages ?? throw new ArgumentNullException(nameof(pages));

            if (pages.Count > byte.MaxValue || pages.Any(items => items.ItemIds.Count > MaximumItemCount))
            {
                throw new ArgumentException(
                    $"A trade page has at most {byte.MaxValue} pages of at most {MaximumItemCount} items each.");
            }
        }

        public uint NpcId { get; }

        public byte TradeType { get; }

        public uint Parameter { get; }

        public IReadOnlyList<TradePageItems> Pages { get; }

        public static TradePage Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var tradeType = packet.ReadByte();
            var parameter = packet.ReadUInt();
            var pages = new TradePageItems[packet.ReadByte()];

            for (var page = 0; page < pages.Length; page++)
            {
                pages[page] = TradePageItems.Read(packet, tradeType == GoodsType);
            }

            return new TradePage(npcId, tradeType, parameter, pages);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(TradeType);
            packet.WriteUInt(Parameter);
            packet.WriteByte((byte)Pages.Count);

            foreach (var page in Pages)
            {
                page.Write(packet, TradeType == GoodsType);
            }
        }
    }
}
