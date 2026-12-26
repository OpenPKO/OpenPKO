using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BoatSelectRequestTests
    {
        private const string SalvageSecondBoatOfNpcBytes = "0000002A" + "04" + "01";

        [Test]
        public void A_select_is_the_npc_id_then_the_list_type_then_the_boat_index()
        {
            var packet = new PacketWriter();
            new BoatSelectRequest(42, BerthList.SalvageList, 1).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SalvageSecondBoatOfNpcBytes)));
        }

        [Test]
        public void A_select_reads_the_npc_id_the_list_type_and_the_boat_index()
        {
            var packet = new PacketReader(Hex.Bytes(SalvageSecondBoatOfNpcBytes));

            var request = BoatSelectRequest.Read(packet);

            Assert.That(request.NpcId, Is.EqualTo(42));
            Assert.That(request.ListType, Is.EqualTo(BerthList.SalvageList));
            Assert.That(request.BoatIndex, Is.EqualTo(1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_select_with_no_boat_index_throws()
        {
            Assert.That(
                () => BoatSelectRequest.Read(new PacketReader(Hex.Bytes("0000002A" + "04"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
