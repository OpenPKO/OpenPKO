using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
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

        [Test]
        public void A_guild_notice_reads_and_writes_one_string()
        {
            var packet = new PacketWriter();
            new GuildNotice("Hello").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(HelloBytes)));
            Assert.That(GuildNotice.Read(new PacketReader(Hex.Bytes(HelloBytes))).Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_broadcast_reads_and_writes_the_sender_name_then_the_text()
        {
            const string bytes = "0003" + "474D" + "00" + HelloBytes;
            var packet = new PacketWriter();
            new Broadcast("GM", "Hello").Write(packet);

            var broadcast = Broadcast.Read(new PacketReader(Hex.Bytes(bytes)));

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(bytes)));
            Assert.That(broadcast.SenderName, Is.EqualTo("GM"));
            Assert.That(broadcast.Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_scroll_text_reads_and_writes_the_text_the_count_and_the_colour()
        {
            const string bytes = HelloBytes + "00000002" + "FFF6E58D";
            var packet = new PacketWriter();
            new ScrollText("Hello", 2, 0xFFF6E58D).Write(packet);

            var scrollText = ScrollText.Read(new PacketReader(Hex.Bytes(bytes)));

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(bytes)));
            Assert.That(scrollText.Text, Is.EqualTo("Hello"));
            Assert.That(scrollText.Count, Is.EqualTo(2));
            Assert.That(scrollText.Color, Is.EqualTo(0xFFF6E58D));
        }

        [Test]
        public void A_popup_notice_reads_and_writes_one_string()
        {
            var packet = new PacketWriter();
            new PopupNotice("Hello").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(HelloBytes)));
            Assert.That(PopupNotice.Read(new PacketReader(Hex.Bytes(HelloBytes))).Text, Is.EqualTo("Hello"));
        }
    }
}
