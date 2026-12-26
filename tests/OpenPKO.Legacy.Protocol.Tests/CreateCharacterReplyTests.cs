using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class CreateCharacterReplyTests
    {
        private const ushort Created = 0;
        private const ushort SameCharacterName = 526;

        [Test]
        public void A_reply_decodes_the_success_code()
        {
            var reply = CreateCharacterReply.Read(new PacketReader(Hex.Bytes("0000")));

            Assert.That(reply.Code, Is.EqualTo(Created));
        }

        [Test]
        public void A_reply_the_group_server_refused_decodes_its_code()
        {
            var reply = CreateCharacterReply.Read(new PacketReader(Hex.Bytes("020E")));

            Assert.That(reply.Code, Is.EqualTo(SameCharacterName));
        }

        [Test]
        public void A_reply_writes_the_bytes_the_gate_sends()
        {
            var packet = new PacketWriter();
            new CreateCharacterReply(SameCharacterName).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("020E")));
        }

        [Test]
        public void A_reply_with_no_bytes_throws()
        {
            Assert.That(
                () => CreateCharacterReply.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
