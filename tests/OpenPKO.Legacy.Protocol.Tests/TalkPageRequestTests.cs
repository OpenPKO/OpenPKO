using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TalkPageRequestTests
    {
        private const string RequestBytes = "0000002A" + "012E" + "00";

        [Test]
        public void A_talk_page_request_writes_the_npc_id_then_the_talk_page_sub_command_302_then_the_command()
        {
            var packet = new PacketWriter();
            new TalkPageRequest(42, 0).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(RequestBytes)));
        }

        [Test]
        public void A_talk_page_request_reads_the_npc_id_and_the_command()
        {
            var packet = new PacketReader(Hex.Bytes(RequestBytes));

            var request = TalkPageRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.Command, Is.EqualTo(0));
        }

        [Test]
        public void A_request_with_another_sub_command_throws()
        {
            Assert.That(
                () => TalkPageRequest.Read(new PacketReader(Hex.Bytes("0000002A" + "012F" + "00" + "00"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
