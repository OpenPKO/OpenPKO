using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class CharacterEffectNoticeTests
    {
        private const string RestoreEffectOfCharacterFourHex = "00000004" + "00000072";

        [Test]
        public void A_character_effect_notice_names_the_character_and_the_effect()
        {
            var packet = new PacketReader(Hex.Bytes(RestoreEffectOfCharacterFourHex));

            var notice = CharacterEffectNotice.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(notice.WorldId, Is.EqualTo(4u));
            Assert.That(notice.EffectId, Is.EqualTo(114));
        }

        [Test]
        public void A_character_effect_notice_writes_the_world_id_then_the_effect_id()
        {
            var packet = new PacketWriter();

            new CharacterEffectNotice(4, 114).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(RestoreEffectOfCharacterFourHex)));
        }

        [TestCase("", TestName = "{m} (no bytes)")]
        [TestCase("00000004", TestName = "{m} (no effect id)")]
        public void A_cut_character_effect_notice_throws(string hex)
        {
            Assert.That(() => CharacterEffectNotice.Read(new PacketReader(Hex.Bytes(hex))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
