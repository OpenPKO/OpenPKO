using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemUseNoticeTests
    {
        private const string FireworkUseOfCharacterFourHex = "00000004" + "0D14";

        [Test]
        public void An_item_use_notice_names_the_character_and_the_item()
        {
            var packet = new PacketReader(Hex.Bytes(FireworkUseOfCharacterFourHex));

            var notice = ItemUseNotice.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(notice.WorldId, Is.EqualTo(4u));
            Assert.That(notice.ItemId, Is.EqualTo(3348));
        }

        [Test]
        public void An_item_use_notice_writes_the_world_id_then_the_item_id()
        {
            var packet = new PacketWriter();

            new ItemUseNotice(4, 3348).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(FireworkUseOfCharacterFourHex)));
        }

        [TestCase("", TestName = "{m} (no bytes)")]
        [TestCase("00000004", TestName = "{m} (no item id)")]
        public void A_cut_item_use_notice_throws(string hex)
        {
            Assert.That(() => ItemUseNotice.Read(new PacketReader(Hex.Bytes(hex))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
