using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class StallRequestTests
    {
        private const string CapturedSetupBytes = "000C" + "4672657368206672756974" + "00" + "02"
                                                  + "00" + "00000078" + "05" + "0C"
                                                  + "04" + "00001194" + "01" + "0A";

        private const string CapturedOpenBytes = "00000016";

        private const string CapturedBuyBytes = "00000016" + "00" + "02" + "00";

        private const uint SellerId = 0x16;

        [Test]
        public void A_setup_request_is_the_stall_name_the_goods_count_and_the_grid_price_count_and_bag_slot_of_each()
        {
            var request = new StallAllDataRequest("Fresh fruit",
                [new StallGoods(0, 120, 5, 12), new StallGoods(4, 4500, 1, 10)]);

            Assert.That(Write(request.Write), Is.EqualTo(Hex.Bytes(CapturedSetupBytes)));
        }

        [Test]
        public void A_setup_request_reads_what_it_writes()
        {
            var request = StallAllDataRequest.Read(new PacketReader(Hex.Bytes(CapturedSetupBytes)));

            Assert.That(request.Name, Is.EqualTo("Fresh fruit"));
            Assert.That(request.Goods, Has.Count.EqualTo(2));
            Assert.That(request.Goods[1].Grid, Is.EqualTo(4));
            Assert.That(request.Goods[1].Price, Is.EqualTo(4500));
            Assert.That(request.Goods[1].Count, Is.EqualTo(1));
            Assert.That(request.Goods[1].BagSlot, Is.EqualTo(10));
        }

        [Test]
        public void An_open_request_is_the_world_id_of_the_seller()
        {
            Assert.That(Write(new StallOpenRequest(SellerId).Write), Is.EqualTo(Hex.Bytes(CapturedOpenBytes)));
            Assert.That(StallOpenRequest.Read(new PacketReader(Hex.Bytes(CapturedOpenBytes))).SellerId,
                Is.EqualTo(SellerId));
        }

        [Test]
        public void A_buy_request_is_the_seller_the_stall_grid_the_count_and_the_target_bag_slot()
        {
            var request = StallBuyRequest.Read(new PacketReader(Hex.Bytes("00000016" + "04" + "03" + "0B")));

            Assert.That(Write(new StallBuyRequest(SellerId, 0, 2, 0).Write), Is.EqualTo(Hex.Bytes(CapturedBuyBytes)));
            Assert.That(request.SellerId, Is.EqualTo(SellerId));
            Assert.That(request.Grid, Is.EqualTo(4));
            Assert.That(request.Count, Is.EqualTo(3));
            Assert.That(request.BagSlot, Is.EqualTo(11));
        }

        [Test]
        public void A_close_request_has_no_body()
        {
            Assert.That(Write(new StallCloseRequest().Write), Is.Empty);
            Assert.That(StallCloseRequest.Read(new PacketReader(new byte[0])), Is.Not.Null);
        }

        [Test]
        public void An_offline_mode_request_has_no_body()
        {
            Assert.That(Write(new OfflineModeRequest().Write), Is.Empty);
            Assert.That(OfflineModeRequest.Read(new PacketReader(new byte[0])), Is.Not.Null);
        }

        private static byte[] Write(System.Action<PacketWriter> write)
        {
            var packet = new PacketWriter();

            write(packet);

            return packet.ToArray();
        }
    }
}
