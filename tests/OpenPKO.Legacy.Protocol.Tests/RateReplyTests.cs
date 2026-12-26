using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class RateReplyTests
    {
        private const string OneAndAHalfHex = "0000C03F";

        [Test]
        public void A_rate_reply_reads_the_float_in_the_byte_order_of_the_server()
        {
            var packet = new PacketReader(Hex.Bytes(OneAndAHalfHex));

            var reply = RateReply.Read(packet);

            Assert.That(reply.Rate, Is.EqualTo(1.5f));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_rate_reply_writes_back_the_bytes_it_read()
        {
            var packet = new PacketWriter();

            RateReply.Read(new PacketReader(Hex.Bytes(OneAndAHalfHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(OneAndAHalfHex)));
        }

        [Test]
        public void A_rate_reply_that_runs_out_of_bytes_throws()
        {
            Assert.That(() => RateReply.Read(new PacketReader(Hex.Bytes("0000C0"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
