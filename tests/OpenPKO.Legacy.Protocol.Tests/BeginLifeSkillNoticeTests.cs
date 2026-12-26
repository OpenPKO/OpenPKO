using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BeginLifeSkillNoticeTests
    {
        private const string CapturedSubstanceGeneratorBytes = "00000000";

        [Test]
        public void A_life_skill_start_is_the_type()
        {
            var notice = BeginLifeSkillNotice.Read(new PacketReader(Hex.Bytes(CapturedSubstanceGeneratorBytes)));

            Assert.That(notice.Type, Is.EqualTo(0));
        }

        [Test]
        public void A_life_skill_start_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new BeginLifeSkillNotice(3).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000003")));
        }

        [Test]
        public void A_life_skill_start_with_no_type_throws()
        {
            Assert.That(() => BeginLifeSkillNotice.Read(new PacketReader(Hex.Bytes("0000"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
