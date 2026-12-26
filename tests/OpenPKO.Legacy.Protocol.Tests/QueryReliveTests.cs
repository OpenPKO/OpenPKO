using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class QueryReliveTests
    {
        private const uint WorldId = 42;
        private const string Text = "Accept?";
        private const byte OriginType = 2;

        private const string QueryBytes = "0000002A" + "0008" + "4163636570743F" + "00" + "02";

        [Test]
        public void A_query_reads_the_world_id_the_text_and_the_relive_type()
        {
            var packet = new PacketReader(Hex.Bytes(QueryBytes));

            var query = QueryRelive.Read(packet);

            Assert.That(query.WorldId, Is.EqualTo(WorldId));
            Assert.That(query.Text, Is.EqualTo(Text));
            Assert.That(query.ReliveType, Is.EqualTo(OriginType));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_query_writes_the_id_then_the_text_as_a_string_then_the_type()
        {
            var packet = new PacketWriter();
            new QueryRelive(WorldId, Text, OriginType).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(QueryBytes)));
        }

        [Test]
        public void A_query_with_no_type_throws()
        {
            Assert.That(
                () => QueryRelive.Read(new PacketReader(Hex.Bytes("0000002A" + "0008" + "4163636570743F" + "00"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
