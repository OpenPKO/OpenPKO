using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class MissionRequestTests
    {
        private const string SelectBytes = "0000002A" + "0142" + "04" + "02";

        private const string DeliveryBytes = "0000002A" + "0142" + "07" + "01" + "00";

        [Test]
        public void A_mission_select_request_writes_the_npc_then_sub_command_322_then_select_4_and_the_index()
        {
            var packet = new PacketWriter();
            new MissionSelectRequest(42, 2).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SelectBytes)));
        }

        [Test]
        public void A_mission_select_request_reads_the_npc_and_the_index()
        {
            var packet = new PacketReader(Hex.Bytes(SelectBytes));

            var request = MissionSelectRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.Index, Is.EqualTo(2));
        }

        [Test]
        public void A_mission_page_request_writes_the_npc_then_322_then_the_command_the_prize_and_the_parameter()
        {
            var packet = new PacketWriter();
            new MissionPageRequest(42, MissionPage.Delivery, 1, 0).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(DeliveryBytes)));
        }

        [Test]
        public void A_mission_page_request_reads_the_npc_the_command_the_prize_and_the_parameter()
        {
            var packet = new PacketReader(Hex.Bytes(DeliveryBytes));

            var request = MissionPageRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.Command, Is.EqualTo(MissionPage.Delivery));
            Assert.That(request.SelectedPrize, Is.EqualTo(1));
            Assert.That(request.Parameter, Is.EqualTo(0));
        }

        [Test]
        public void A_mission_request_with_another_sub_command_throws()
        {
            Assert.That(() => MissionSelectRequest.Read(new PacketReader(Hex.Bytes("0000002A" + "012E" + "04" + "02"))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => MissionPageRequest.Read(new PacketReader(Hex.Bytes("0000002A" + "012E" + "07" + "01" + "00"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_mission_log_info_request_and_a_mission_log_clear_request_write_the_mission_id()
        {
            var info = new PacketWriter();
            var clear = new PacketWriter();

            new MissionLogInfoRequest(1234).Write(info);
            new MissionLogClearRequest(1234).Write(clear);

            Assert.That(info.ToArray(), Is.EqualTo(Hex.Bytes("04D2")));
            Assert.That(clear.ToArray(), Is.EqualTo(Hex.Bytes("04D2")));
            Assert.That(MissionLogInfoRequest.Read(new PacketReader(Hex.Bytes("04D2"))).Id, Is.EqualTo(1234));
            Assert.That(MissionLogClearRequest.Read(new PacketReader(Hex.Bytes("04D2"))).Id, Is.EqualTo(1234));
        }

        [Test]
        public void A_mission_log_request_has_no_body()
        {
            var packet = new PacketWriter();

            new MissionLogRequest().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }
    }
}
