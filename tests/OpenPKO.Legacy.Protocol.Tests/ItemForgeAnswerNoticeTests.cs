using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemForgeAnswerNoticeTests
    {
        [Test]
        public void A_long_forge_answer_is_the_character_id_the_type_and_the_result()
        {
            var notice = ItemForgeAnswerNotice.Read(new PacketReader(Hex.Bytes("B00028CA" + "01" + "02")));

            Assert.That(notice.CharacterId, Is.EqualTo(0xB00028CA));
            Assert.That(notice.Type, Is.EqualTo(1));
            Assert.That(notice.Result, Is.EqualTo(2));
        }

        [Test]
        public void A_short_forge_answer_is_a_rejection_with_the_type_and_result_zero()
        {
            var notice = ItemForgeAnswerNotice.Read(new PacketReader(Hex.Bytes("09" + "00")));

            Assert.That(notice.CharacterId, Is.Null);
            Assert.That(notice.Type, Is.EqualTo(9));
            Assert.That(notice.Result, Is.Zero);
        }

        [Test]
        public void A_long_forge_answer_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new ItemForgeAnswerNotice(0xB00028CA, 5, 1).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("B00028CA" + "05" + "01")));
        }

        [Test]
        public void A_rejection_writes_the_type_and_zero()
        {
            var packet = new PacketWriter();

            ItemForgeAnswerNotice.Rejection(2).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("02" + "00")));
        }

        [Test]
        public void A_forge_answer_of_three_bytes_throws()
        {
            Assert.That(() => ItemForgeAnswerNotice.Read(new PacketReader(Hex.Bytes("B00028"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
