using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TradeGoodsRequestTests
    {
        private const string BuyNineOfSecondItemIntoCargoSlotThreeBytes =
            "0000002A" + "0135" + "03" + "00000004" + "00" + "01" + "03" + "09";

        private const string SellSixFromCargoSlotTwoBytes = "0000002A" + "0135" + "02" + "00000004" + "02" + "06";

        private const string SelectSecondBoatBytes = "0000002A" + "0135" + "04" + "01";

        [Test]
        public void A_goods_buy_is_the_npc_id_the_sub_command_the_type_the_boat_id_the_page_the_index_the_cargo_slot_and_the_count()
        {
            var packet = new PacketWriter();
            new TradeGoodsBuyRequest(42, 4, 0, 1, 3, 9).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(BuyNineOfSecondItemIntoCargoSlotThreeBytes)));
        }

        [Test]
        public void A_goods_buy_reads_the_fields_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(BuyNineOfSecondItemIntoCargoSlotThreeBytes));

            var request = TradeGoodsBuyRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.BoatId, Is.EqualTo(4u));
            Assert.That(request.Page, Is.Zero);
            Assert.That(request.Index, Is.EqualTo(1));
            Assert.That(request.CargoSlot, Is.EqualTo(3));
            Assert.That(request.Count, Is.EqualTo(9));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_goods_sale_is_the_npc_id_the_sub_command_the_type_the_boat_id_the_cargo_slot_and_the_count()
        {
            var packet = new PacketWriter();
            new TradeGoodsSaleRequest(42, 4, 2, 6).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SellSixFromCargoSlotTwoBytes)));
        }

        [Test]
        public void A_goods_sale_reads_the_fields_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(SellSixFromCargoSlotTwoBytes));

            var request = TradeGoodsSaleRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.BoatId, Is.EqualTo(4u));
            Assert.That(request.CargoSlot, Is.EqualTo(2));
            Assert.That(request.Count, Is.EqualTo(6));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_boat_select_is_the_npc_id_the_sub_command_the_type_and_the_boat_index()
        {
            var packet = new PacketWriter();
            new TradeBoatSelectRequest(42, 1).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SelectSecondBoatBytes)));
        }

        [Test]
        public void A_boat_select_reads_the_fields_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(SelectSecondBoatBytes));

            var request = TradeBoatSelectRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.BoatIndex, Is.EqualTo(1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_goods_sale_read_as_a_goods_buy_throws()
        {
            Assert.That(() => TradeGoodsBuyRequest.Read(new PacketReader(Hex.Bytes(SellSixFromCargoSlotTwoBytes))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_boat_select_read_as_a_goods_sale_throws()
        {
            Assert.That(() => TradeGoodsSaleRequest.Read(new PacketReader(Hex.Bytes(SelectSecondBoatBytes))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
