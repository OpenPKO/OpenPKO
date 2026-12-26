using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class AttributeReassignRequestTests
    {
        [Test]
        public void An_attribute_reassign_is_the_count_then_a_short_id_and_an_int_value_for_each_attribute()
        {
            var packet = new PacketWriter();
            new AttributeReassignRequest([new CharacterAttribute(25, 1), new CharacterAttribute(29, 300)])
                .Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("02" + "0019" + "00000001" + "001D" + "0000012C")));
        }

        [Test]
        public void An_attribute_reassign_reads_the_ids_and_the_values()
        {
            var request = AttributeReassignRequest.Read(new PacketReader(Hex.Bytes("01" + "001B" + "00000003")));

            var attribute = request.Attributes.Single();
            Assert.That(attribute.Id, Is.EqualTo(27));
            Assert.That(attribute.Value, Is.EqualTo(3));
        }

        [Test]
        public void An_attribute_reassign_that_runs_out_of_bytes_throws()
        {
            Assert.That(() => AttributeReassignRequest.Read(new PacketReader(Hex.Bytes("01" + "0019"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void An_attribute_reassign_with_an_id_above_a_byte_throws()
        {
            Assert.That(() => AttributeReassignRequest.Read(new PacketReader(Hex.Bytes("01" + "0100" + "00000001"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
