using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemRepairAskNoticeTests
    {
        [Test]
        public void A_repair_price_is_the_item_name_and_the_gold()
        {
            var notice = ItemRepairAskNotice.Read(new PacketReader(Hex.Bytes("0004" + "416C6C00" + "000004D2")));

            Assert.That(notice.ItemName, Is.EqualTo("All"));
            Assert.That(notice.Gold, Is.EqualTo(1234));
        }

        [Test]
        public void A_repair_price_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new ItemRepairAskNotice("All", 1234).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("0004" + "416C6C00" + "000004D2")));
        }

        [Test]
        public void A_repair_price_with_no_gold_throws()
        {
            Assert.That(() => ItemRepairAskNotice.Read(new PacketReader(Hex.Bytes("0004" + "416C6C00"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
