using NUnit.Framework;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Tests
{
    public class NoticeTests
    {
        private const string HelloBytes = "0006" + "48656C6C6F" + "00";

        [Test]
        public void A_system_info_reads_its_sequence_as_the_text_without_the_end_zero()
        {
            var packet = new PacketReader(Hex.Bytes(HelloBytes));

            var info = SystemInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_system_info_writes_the_text_as_a_sequence_with_an_end_zero()
        {
            var packet = new PacketWriter();
            new SystemInfo("Hello").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(HelloBytes)));
        }

        [Test]
        public void A_system_info_with_more_bytes_after_the_sequence_reads_the_text_only()
        {
            var packet = new PacketReader(Hex.Bytes(HelloBytes + "0000002A"));

            Assert.That(SystemInfo.Read(packet).Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_screen_notice_reads_and_writes_one_string()
        {
            var packet = new PacketWriter();
            new ScreenNotice("Hello").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(HelloBytes)));
            Assert.That(ScreenNotice.Read(new PacketReader(Hex.Bytes(HelloBytes))).Text, Is.EqualTo("Hello"));
        }
    }
}
