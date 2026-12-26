using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TradeDataTests
    {
        private const string ThirdSaleItemWithTwelveLeftBytes =
            "0000002A" + "00" + "02" + "0FA0" + "000C" + "00000136";

        [Test]
        public void Trade_data_reads_the_npc_id_the_page_the_index_the_item_id_the_count_and_the_price()
        {
            var packet = new PacketReader(Hex.Bytes(ThirdSaleItemWithTwelveLeftBytes));

            var data = TradeData.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(data.NpcId, Is.EqualTo(42u));
            Assert.That(data.Page, Is.Zero);
            Assert.That(data.Index, Is.EqualTo(2));
            Assert.That(data.ItemId, Is.EqualTo(4000));
            Assert.That(data.Count, Is.EqualTo(12));
            Assert.That(data.Price, Is.EqualTo(310u));
        }

        [Test]
        public void Trade_data_writes_the_fields_it_reads()
        {
            var packet = new PacketWriter();
            new TradeData(42, 0, 2, 4000, 12, 310).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(ThirdSaleItemWithTwelveLeftBytes)));
        }
    }
}
