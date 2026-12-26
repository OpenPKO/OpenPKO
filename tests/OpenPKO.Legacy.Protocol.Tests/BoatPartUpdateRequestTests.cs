using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BoatPartUpdateRequestTests
    {
        private const string NextHeaderAndPreviousCannonBytes = "02" + "00" + "FF" + "00";

        [Test]
        public void An_update_is_the_header_the_engine_the_cannon_and_the_equipment_index()
        {
            var packet = new PacketWriter();
            new BoatPartUpdateRequest(2, 0, -1, 0).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(NextHeaderAndPreviousCannonBytes)));
        }

        [Test]
        public void An_update_reads_the_signed_part_indexes()
        {
            var packet = new PacketReader(Hex.Bytes(NextHeaderAndPreviousCannonBytes));

            var request = BoatPartUpdateRequest.Read(packet);

            Assert.That(request.HeaderIndex, Is.EqualTo(2));
            Assert.That(request.EngineIndex, Is.Zero);
            Assert.That(request.CannonIndex, Is.EqualTo(-1));
            Assert.That(request.EquipmentIndex, Is.Zero);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_update_with_three_indexes_throws()
        {
            Assert.That(() => BoatPartUpdateRequest.Read(new PacketReader(Hex.Bytes("0200FF"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
