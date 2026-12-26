using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TalkPageTests
    {
        private const string TalkPageBytes = "0000002A" + "00" + "0006" + "416E6E653A" + "00";

        [Test]
        public void A_talk_page_reads_the_npc_id_the_command_and_the_text()
        {
            var packet = new PacketReader(Hex.Bytes(TalkPageBytes));

            var page = TalkPage.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(page.NpcId, Is.EqualTo(42u));
            Assert.That(page.Command, Is.EqualTo(0));
            Assert.That(page.Text, Is.EqualTo("Anne:"));
        }

        [Test]
        public void A_talk_page_writes_the_npc_id_then_the_command_then_the_text()
        {
            var packet = new PacketWriter();
            new TalkPage(42, 0, "Anne:").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(TalkPageBytes)));
        }

        [Test]
        public void A_talk_page_with_no_bytes_throws()
        {
            Assert.That(
                () => TalkPage.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
