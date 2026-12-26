using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class StallNoticeTests
    {
        private const string CapturedAppleBytes = "00" + "0737" + "05" + "00000078" + "001F"
                                                  + "0000" + "0000" + "0000" + "0000" + "00" + "01" + "01"
                                                  + "00000000" + "00000000" + "00000000" + "00";

        private const string CapturedSwordBytes = "04" + "0001" + "01" + "00001194" + "0001"
                                                  + "2710" + "2710" + "0000" + "0000" + "00" + "01" + "01"
                                                  + "00000000" + "3B9ACA00" + "00000000"
                                                  + "01" + "0022" + "0020" + "0023" + "0029" + "00000000"
                                                  + "00000000" + "00000000";

        private const string CapturedAllDataBytes = "00000016" + "02" + "000C" + "4672657368206672756974" + "00"
                                                    + CapturedAppleBytes + CapturedSwordBytes;

        private const string ShipDeedAllDataBytes = "00000016" + "01" + "0006" + "536869707300"
                                                    + "11" + "0F94" + "01" + "00007332" + "002B"
                                                    + "01" + "0007" + "50726F626536" + "00" + "0006" + "0003"
                                                    + "000003DC" + "00000FFA" + "000012FC" + "000004AD"
                                                    + "000004B0" + "000000CA" + "0000012F" + "00000058"
                                                    + "000001C2" + "00000064" + "03" + "18" + "00007332";

        private const string CapturedDeleteGoodsBytes = "00000016" + "04" + "01";

        private const string CapturedCloseBytes = "00000016";

        private const string CapturedStartBytes = "00000016";

        private const string CapturedNameBytes = "00000016" + "000C" + "4672657368206672756974" + "00";

        private const uint SellerId = 0x16;

        [Test]
        public void A_stall_data_notice_is_the_seller_the_goods_count_the_stall_name_and_the_goods()
        {
            var packet = new PacketReader(Hex.Bytes(CapturedAllDataBytes));

            var notice = StallAllDataNotice.Read(packet);

            Assert.That(notice.SellerId, Is.EqualTo(SellerId));
            Assert.That(notice.Name, Is.EqualTo("Fresh fruit"));
            Assert.That(notice.Goods, Has.Count.EqualTo(2));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_stall_item_is_its_grid_the_item_the_count_the_unit_price_the_type_and_the_item_data()
        {
            var goods = StallAllDataNotice.Read(new PacketReader(Hex.Bytes(CapturedAllDataBytes))).Goods[0];

            Assert.That(goods.Grid, Is.EqualTo(0));
            Assert.That(goods.ItemId, Is.EqualTo(1847));
            Assert.That(goods.Count, Is.EqualTo(5));
            Assert.That(goods.Price, Is.EqualTo(120));
            Assert.That(goods.ItemType, Is.EqualTo(31));
            Assert.That(goods.Item.Id, Is.EqualTo(1847));
            Assert.That(goods.Item.Count, Is.EqualTo(5));
            Assert.That(goods.Item.IsTradable, Is.True);
            Assert.That(goods.Boat, Is.Null);
        }

        [Test]
        public void A_stall_item_carries_the_endure_the_forge_and_the_instance_attributes()
        {
            var goods = StallAllDataNotice.Read(new PacketReader(Hex.Bytes(CapturedAllDataBytes))).Goods[1];

            Assert.That(goods.Grid, Is.EqualTo(4));
            Assert.That(goods.ItemId, Is.EqualTo(1));
            Assert.That(goods.Price, Is.EqualTo(4500));
            Assert.That(goods.Item.Endure, Is.EqualTo(new short[] { 10000, 10000 }));
            Assert.That(goods.Item.Forge, Is.EqualTo(1000000000));
            Assert.That(goods.Item.GetInstanceAttribute(34), Is.EqualTo(32));
            Assert.That(goods.Item.GetInstanceAttribute(35), Is.EqualTo(41));
        }

        [Test]
        public void A_ship_deed_in_a_stall_carries_the_boat_data_in_place_of_the_item_data()
        {
            var goods = StallAllDataNotice.Read(new PacketReader(Hex.Bytes(ShipDeedAllDataBytes))).Goods[0];

            Assert.That(goods.Grid, Is.EqualTo(17));
            Assert.That(goods.ItemId, Is.EqualTo(3988));
            Assert.That(goods.ItemType, Is.EqualTo(StallGoodsData.BoatItemType));
            Assert.That(goods.Item, Is.Null);
            Assert.That(goods.Boat.Name, Is.EqualTo("Probe6"));
            Assert.That(goods.Boat.Level, Is.EqualTo(3));
            Assert.That(goods.Boat.Price, Is.EqualTo(29490));
        }

        [Test]
        public void A_ship_deed_with_no_boat_data_is_the_deed_and_a_zero()
        {
            var notice = new StallAllDataNotice(SellerId, "Ships", [StallGoodsData.BoatDeed(2, 3988, 1, 5000, null)]);
            var bytes = Write(notice.Write);

            Assert.That(bytes, Is.EqualTo(Hex.Bytes("00000016" + "01" + "0006" + "536869707300"
                                                    + "02" + "0F94" + "01" + "00001388" + "002B" + "00")));
            Assert.That(StallAllDataNotice.Read(new PacketReader(bytes)).Goods[0].Boat, Is.Null);
        }

        [TestCase(CapturedAllDataBytes)]
        [TestCase(ShipDeedAllDataBytes)]
        public void A_stall_data_notice_writes_what_it_reads(string hex)
        {
            var notice = StallAllDataNotice.Read(new PacketReader(Hex.Bytes(hex)));

            Assert.That(Write(notice.Write), Is.EqualTo(Hex.Bytes(hex)));
        }

        [Test]
        public void A_delete_goods_notice_is_the_seller_the_grid_and_the_sold_count()
        {
            var notice = StallDeleteGoodsNotice.Read(new PacketReader(Hex.Bytes(CapturedDeleteGoodsBytes)));

            Assert.That(notice.SellerId, Is.EqualTo(SellerId));
            Assert.That(notice.Grid, Is.EqualTo(4));
            Assert.That(notice.Count, Is.EqualTo(1));
            Assert.That(Write(notice.Write), Is.EqualTo(Hex.Bytes(CapturedDeleteGoodsBytes)));
        }

        [Test]
        public void A_close_notice_and_a_start_notice_are_the_world_id_of_the_seller()
        {
            Assert.That(StallCloseNotice.Read(new PacketReader(Hex.Bytes(CapturedCloseBytes))).SellerId,
                Is.EqualTo(SellerId));
            Assert.That(StallStartNotice.Read(new PacketReader(Hex.Bytes(CapturedStartBytes))).SellerId,
                Is.EqualTo(SellerId));
            Assert.That(Write(new StallCloseNotice(SellerId).Write), Is.EqualTo(Hex.Bytes(CapturedCloseBytes)));
            Assert.That(Write(new StallStartNotice(SellerId).Write), Is.EqualTo(Hex.Bytes(CapturedStartBytes)));
        }

        [Test]
        public void A_name_notice_is_the_world_id_of_the_seller_and_the_stall_name()
        {
            var notice = StallNameNotice.Read(new PacketReader(Hex.Bytes(CapturedNameBytes)));

            Assert.That(notice.CharacterId, Is.EqualTo(SellerId));
            Assert.That(notice.Name, Is.EqualTo("Fresh fruit"));
            Assert.That(Write(notice.Write), Is.EqualTo(Hex.Bytes(CapturedNameBytes)));
        }

        private static byte[] Write(System.Action<PacketWriter> write)
        {
            var packet = new PacketWriter();

            write(packet);

            return packet.ToArray();
        }
    }
}
