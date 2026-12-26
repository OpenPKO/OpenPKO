using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TradeItemRequestTests
    {
        private const string BuyFiveOfThirdOtherItemIntoSlotSevenBytes =
            "0000002A" + "0135" + "01" + "02" + "02" + "07" + "05";

        private const string SellTwelveFromSlotFourBytes = "0000002A" + "0135" + "00" + "04" + "0C";

        [Test]
        public void A_buy_is_the_npc_id_the_trade_item_sub_command_the_buy_type_the_page_the_index_the_bag_slot_and_the_count()
        {
            var packet = new PacketWriter();
            new TradeBuyRequest(42, TradePage.OtherPage, 2, 7, 5).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(BuyFiveOfThirdOtherItemIntoSlotSevenBytes)));
        }

        [Test]
        public void A_buy_reads_the_fields_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(BuyFiveOfThirdOtherItemIntoSlotSevenBytes));

            var request = TradeBuyRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.Page, Is.EqualTo(TradePage.OtherPage));
            Assert.That(request.Index, Is.EqualTo(2));
            Assert.That(request.BagSlot, Is.EqualTo(7));
            Assert.That(request.Count, Is.EqualTo(5));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_sale_is_the_npc_id_the_trade_item_sub_command_the_sale_type_the_bag_slot_and_the_count()
        {
            var packet = new PacketWriter();
            new TradeSaleRequest(42, 4, 12).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SellTwelveFromSlotFourBytes)));
        }

        [Test]
        public void A_sale_reads_the_fields_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(SellTwelveFromSlotFourBytes));

            var request = TradeSaleRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.BagSlot, Is.EqualTo(4));
            Assert.That(request.Count, Is.EqualTo(12));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_sale_read_as_a_buy_throws()
        {
            Assert.That(() => TradeBuyRequest.Read(new PacketReader(Hex.Bytes(SellTwelveFromSlotFourBytes))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
