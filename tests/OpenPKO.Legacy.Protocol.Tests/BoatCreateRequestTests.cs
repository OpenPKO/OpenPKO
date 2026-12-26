using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BoatCreateRequestTests
    {
        private const string PearlWithSecondHeaderAndLastCannonBytes =
            "0006" + "506561726C00" + "01" + "00" + "FF" + "02";

        [Test]
        public void A_create_is_the_boat_name_then_the_header_the_engine_the_cannon_and_the_equipment_index()
        {
            var packet = new PacketWriter();
            new BoatCreateRequest("Pearl", 1, 0, -1, 2).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(PearlWithSecondHeaderAndLastCannonBytes)));
        }

        [Test]
        public void A_create_reads_the_name_and_the_signed_part_indexes()
        {
            var packet = new PacketReader(Hex.Bytes(PearlWithSecondHeaderAndLastCannonBytes));

            var request = BoatCreateRequest.Read(packet);

            Assert.That(request.Name, Is.EqualTo("Pearl"));
            Assert.That(request.HeaderIndex, Is.EqualTo(1));
            Assert.That(request.EngineIndex, Is.Zero);
            Assert.That(request.CannonIndex, Is.EqualTo(-1), "the server takes -1 as the last option");
            Assert.That(request.EquipmentIndex, Is.EqualTo(2));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_create_with_no_equipment_index_throws()
        {
            var cut = PearlWithSecondHeaderAndLastCannonBytes.Substring(0,
                PearlWithSecondHeaderAndLastCannonBytes.Length - 2);

            Assert.That(() => BoatCreateRequest.Read(new PacketReader(Hex.Bytes(cut))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
