using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class LifeSkillAnswerNoticeTests
    {
        private const string CapturedManufacturingRunBytes = "00000000" + "000A" + "0001" + "00";

        private const string CapturedManufacturingRejectionBytes = "00000000" + "0000" + "0001" + "00";

        [Test]
        public void A_manufacturing_run_is_the_type_the_run_time_and_an_empty_text()
        {
            var notice = LifeSkillAnswerNotice.Read(new PacketReader(Hex.Bytes(CapturedManufacturingRunBytes)));

            Assert.That(notice.Type, Is.EqualTo(0));
            Assert.That(notice.RunTime, Is.EqualTo(10));
            Assert.That(notice.Text, Is.Empty);
        }

        [Test]
        public void A_manufacturing_rejection_has_the_run_time_zero()
        {
            var notice = LifeSkillAnswerNotice.Read(new PacketReader(Hex.Bytes(CapturedManufacturingRejectionBytes)));

            Assert.That(notice.Type, Is.EqualTo(0));
            Assert.That(notice.RunTime, Is.EqualTo(0));
            Assert.That(notice.Text, Is.Empty);
        }

        [Test]
        public void A_life_skill_run_is_the_type_the_run_time_and_the_text()
        {
            var notice = LifeSkillAnswerNotice.Read(new PacketReader(Hex.Bytes("00000001" + "000C" + "0006"
                                                                               + "3438323133" + "00")));

            Assert.That(notice.Type, Is.EqualTo(1));
            Assert.That(notice.RunTime, Is.EqualTo(12));
            Assert.That(notice.Text, Is.EqualTo("48213"));
        }

        [Test]
        public void A_life_skill_run_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new LifeSkillAnswerNotice(0, 0, string.Empty).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000000" + "0000" + "0001" + "00")));
        }

        [Test]
        public void A_life_skill_run_with_no_text_throws()
        {
            Assert.That(() => LifeSkillAnswerNotice.Read(new PacketReader(Hex.Bytes("00000000" + "000C"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
