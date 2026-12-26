using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemForgeAskNoticeTests
    {
        [Test]
        public void A_forge_cost_is_the_type_and_the_gold()
        {
            var notice = ItemForgeAskNotice.Read(new PacketReader(Hex.Bytes("01" + "0007A120")));

            Assert.That(notice.Type, Is.EqualTo(1));
            Assert.That(notice.Gold, Is.EqualTo(500_000));
        }

        [Test]
        public void A_forge_cost_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new ItemForgeAskNotice(9, 40_000).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("09" + "00009C40")));
        }

        [Test]
        public void A_forge_cost_with_no_gold_throws()
        {
            Assert.That(() => ItemForgeAskNotice.Read(new PacketReader(Hex.Bytes("01"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
