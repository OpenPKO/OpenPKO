using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class LifeSkillAskNoticeTests
    {
        private const string CapturedManufacturingSuccessBytes = "00000000" + "001B" + "0003" + "3131" + "00";

        private const string CapturedManufacturingFailBytes = "00000000" + "FFFF" + "0001" + "00";

        [Test]
        public void A_manufacturing_success_is_the_product_bag_slot_and_the_quality()
        {
            var notice = LifeSkillAskNotice.Read(new PacketReader(Hex.Bytes(CapturedManufacturingSuccessBytes)));

            Assert.That(notice.Type, Is.EqualTo(0));
            Assert.That(notice.Result, Is.EqualTo(27));
            Assert.That(notice.Text, Is.EqualTo("11"));
        }

        [Test]
        public void A_manufacturing_fail_after_a_server_check_has_the_result_minus_one_and_no_quality()
        {
            var notice = LifeSkillAskNotice.Read(new PacketReader(Hex.Bytes(CapturedManufacturingFailBytes)));

            Assert.That(notice.Type, Is.EqualTo(0));
            Assert.That(notice.Result, Is.EqualTo(-1));
            Assert.That(notice.Text, Is.Empty);
        }

        [Test]
        public void A_life_skill_result_is_the_type_the_result_and_the_text()
        {
            var notice = LifeSkillAskNotice.Read(new PacketReader(Hex.Bytes("00000002" + "0011" + "0006"
                                                                            + "362C342C33" + "00")));

            Assert.That(notice.Type, Is.EqualTo(2));
            Assert.That(notice.Result, Is.EqualTo(17));
            Assert.That(notice.Text, Is.EqualTo("6,4,3"));
        }

        [Test]
        public void A_life_skill_fail_has_the_result_minus_one()
        {
            var notice = LifeSkillAskNotice.Read(new PacketReader(Hex.Bytes("00000000" + "FFFF" + "0002" + "31"
                                                                            + "00")));

            Assert.That(notice.Result, Is.EqualTo(-1));
            Assert.That(notice.Text, Is.EqualTo("1"));
        }

        [Test]
        public void A_life_skill_result_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new LifeSkillAskNotice(0, 5, "11").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000000" + "0005" + "0003" + "3131" + "00")));
        }

        [Test]
        public void A_life_skill_result_with_no_text_throws()
        {
            Assert.That(() => LifeSkillAskNotice.Read(new PacketReader(Hex.Bytes("00000000" + "0005"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
