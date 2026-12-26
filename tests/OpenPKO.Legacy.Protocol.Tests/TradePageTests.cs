using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TradePageTests
    {
        private const string BuyHead = "0000002A" + "01" + "00000000";

        private const string WeaponPage = "00" + "02" + "0121" + "0122";

        private const string DefencePage = "01" + "01" + "01D2";

        private const string OtherPage = "02" + "03" + "0BB8" + "FFFF" + "0BB9";

        private const string ThreePagesBytes = BuyHead + "03" + WeaponPage + DefencePage + OtherPage;

        [Test]
        public void A_trade_page_reads_the_npc_id_the_trade_type_the_parameter_and_each_page_with_its_item_ids()
        {
            var packet = new PacketReader(Hex.Bytes(ThreePagesBytes));

            var page = TradePage.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(page.NpcId, Is.EqualTo(42u));
            Assert.That(page.TradeType, Is.EqualTo(TradePage.BuyType));
            Assert.That(page.Parameter, Is.Zero);
            Assert.That(page.Pages.Select(items => items.ItemType),
                Is.EqualTo(new[] { TradePage.WeaponPage, TradePage.DefencePage, TradePage.OtherPage }));
            Assert.That(page.Pages[0].ItemIds, Is.EqualTo(new ushort[] { 289, 290 }));
            Assert.That(page.Pages[1].ItemIds, Is.EqualTo(new ushort[] { 466 }));
            Assert.That(page.Pages[2].ItemIds, Is.EqualTo(new ushort[] { 3000, TradePage.NoItem, 3001 }));
        }

        [Test]
        public void A_trade_page_with_one_page_has_only_that_page()
        {
            var page = TradePage.Read(new PacketReader(Hex.Bytes(BuyHead + "01" + OtherPage)));

            Assert.That(page.Pages.Single().ItemType, Is.EqualTo(TradePage.OtherPage));
            Assert.That(page.Pages.Single().ItemIds, Has.Count.EqualTo(3));
        }

        [Test]
        public void A_trade_page_with_no_pages_has_an_empty_page_list()
        {
            var packet = new PacketReader(Hex.Bytes(BuyHead + "00"));

            var page = TradePage.Read(packet);

            Assert.That(page.Pages, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_trade_page_reads_at_most_120_item_ids_of_a_page_as_the_legacy_client_does()
        {
            var ids = string.Concat(Enumerable.Range(1, 130).Select(id => id.ToString("X4")));
            var packet = new PacketReader(Hex.Bytes(BuyHead + "01" + "02" + "82" + ids));

            var page = TradePage.Read(packet);

            Assert.That(page.Pages.Single().ItemIds, Is.EqualTo(Enumerable.Range(1, 120).Select(id => (ushort)id)));
            Assert.That(packet.Remaining, Is.EqualTo(10 * 2));
        }

        [Test]
        public void A_sea_trade_page_reads_the_count_the_price_and_the_level_of_each_item()
        {
            var bytes = "0000002A" + "02" + "00000007" + "01" + "02" + "01" + "0BB8" + "0005" + "00000064" + "03";

            var page = TradePage.Read(new PacketReader(Hex.Bytes(bytes)));

            Assert.That(page.TradeType, Is.EqualTo(TradePage.GoodsType));
            Assert.That(page.Parameter, Is.EqualTo(7u));
            Assert.That(page.Pages.Single().ItemIds, Is.EqualTo(new ushort[] { 3000 }));
            Assert.That(page.Pages.Single().Goods.Single(),
                Is.EqualTo(new TradeGoods(Count: 5, Price: 100, Level: 3)));
        }

        [Test]
        public void A_trade_page_writes_its_fields_in_the_order_it_reads_them()
        {
            var packet = new PacketWriter();
            new TradePage(42, TradePage.BuyType, 0, [
                new TradePageItems(TradePage.WeaponPage, [289, 290]),
                new TradePageItems(TradePage.DefencePage, [466]),
                new TradePageItems(TradePage.OtherPage, [3000, TradePage.NoItem, 3001]),
            ]).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(ThreePagesBytes)));
        }

        [Test]
        public void A_trade_page_cut_inside_the_item_ids_throws()
        {
            Assert.That(
                () => TradePage.Read(new PacketReader(Hex.Bytes(BuyHead + "01" + "00" + "02" + "0121"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_trade_page_with_no_bytes_throws()
        {
            Assert.That(() => TradePage.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
