using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallAllDataNotice
    {
        public StallAllDataNotice(uint sellerId, string name, IReadOnlyList<StallGoodsData> goods)
        {
            SellerId = sellerId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Goods = goods ?? throw new ArgumentNullException(nameof(goods));

            if (goods.Count > byte.MaxValue)
            {
                throw new ArgumentException($"A stall carries {byte.MaxValue} goods at most, not {goods.Count}.",
                    nameof(goods));
            }
        }

        public uint SellerId { get; }

        public string Name { get; }

        public IReadOnlyList<StallGoodsData> Goods { get; }

        public static StallAllDataNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sellerId = packet.ReadUInt();
            var goods = new StallGoodsData[packet.ReadByte()];
            var name = packet.ReadString();

            for (var index = 0; index < goods.Length; index++)
            {
                goods[index] = StallGoodsData.Read(packet);
            }

            return new StallAllDataNotice(sellerId, name, goods);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(SellerId);
            packet.WriteByte((byte)Goods.Count);
            packet.WriteString(Name);

            foreach (var goods in Goods)
            {
                goods.Write(packet);
            }
        }
    }
}
