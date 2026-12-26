using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class EntityEventRequestTests
    {
        private const string BerthBytes = "B00028C4";

        [Test]
        public void An_entity_event_is_the_entity_id_and_nothing_else()
        {
            var packet = new PacketWriter();
            new EntityEventRequest(0xB00028C4).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(BerthBytes)));
        }

        [Test]
        public void An_entity_event_reads_the_entity_id()
        {
            var packet = new PacketReader(Hex.Bytes(BerthBytes));

            Assert.That(EntityEventRequest.Read(packet).EntityId, Is.EqualTo(0xB00028C4));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_entity_event_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => EntityEventRequest.Read(new PacketReader(Hex.Bytes("B000"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
