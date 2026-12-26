using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BoatLaunchRequestTests
    {
        private const string SecondBoatOfNpcBytes = "0000002A" + "01";

        [Test]
        public void A_launch_is_the_npc_id_then_the_boat_index()
        {
            var packet = new PacketWriter();
            new BoatLaunchRequest(42, 1).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SecondBoatOfNpcBytes)));
        }

        [Test]
        public void A_launch_reads_the_npc_id_and_the_boat_index()
        {
            var packet = new PacketReader(Hex.Bytes(SecondBoatOfNpcBytes));

            var request = BoatLaunchRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42));
            Assert.That(request.BoatIndex, Is.EqualTo(1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_launch_with_no_boat_index_throws()
        {
            Assert.That(
                () => BoatLaunchRequest.Read(new PacketReader(Hex.Bytes("0000002A"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
