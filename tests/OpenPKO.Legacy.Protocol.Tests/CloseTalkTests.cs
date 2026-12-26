using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class CloseTalkTests
    {
        private const string CloseTalkBytes = "0000002A";

        [Test]
        public void A_close_talk_reads_the_npc_id()
        {
            var packet = new PacketReader(Hex.Bytes(CloseTalkBytes));

            var close = CloseTalk.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(close.NpcId, Is.EqualTo(42u));
        }

        [Test]
        public void A_close_talk_writes_the_npc_id()
        {
            var packet = new PacketWriter();
            new CloseTalk(42).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(CloseTalkBytes)));
        }

        [Test]
        public void A_close_talk_with_no_bytes_throws()
        {
            Assert.That(
                () => CloseTalk.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
