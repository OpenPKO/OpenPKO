using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallAllDataRequest
    {
        public StallAllDataRequest(string name, IReadOnlyList<StallGoods> goods)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Goods = goods ?? throw new ArgumentNullException(nameof(goods));

            if (goods.Count > byte.MaxValue)
            {
                throw new ArgumentException($"A stall carries {byte.MaxValue} goods at most, not {goods.Count}.",
                    nameof(goods));
            }
        }

        public string Name { get; }

        public IReadOnlyList<StallGoods> Goods { get; }

        public static StallAllDataRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var name = packet.ReadString();
            var goods = new StallGoods[packet.ReadByte()];

            for (var index = 0; index < goods.Length; index++)
            {
                goods[index] = StallGoods.Read(packet);
            }

            return new StallAllDataRequest(name, goods);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Name);
            packet.WriteByte((byte)Goods.Count);

            foreach (var goods in Goods)
            {
                goods.Write(packet);
            }
        }
    }
}
