using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildManagementTests
    {
        [Test]
        public void An_approve_writes_the_character_id()
        {
            var packet = new PacketWriter();

            new GuildApproveRequest(4).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000004")));
        }

        [Test]
        public void An_approve_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes("00000004"));

            var request = GuildApproveRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.CharacterId, Is.EqualTo(4u));
        }

        [Test]
        public void A_reject_writes_the_character_id()
        {
            var packet = new PacketWriter();

            new GuildRejectRequest(4).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000004")));
        }

        [Test]
        public void A_reject_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes("00000004"));

            var request = GuildRejectRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.CharacterId, Is.EqualTo(4u));
        }

        [Test]
        public void A_kick_writes_the_character_id()
        {
            var packet = new PacketWriter();

            new GuildKickRequest(4).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000004")));
        }

        [Test]
        public void A_kick_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes("00000004"));

            var request = GuildKickRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.CharacterId, Is.EqualTo(4u));
        }

        [Test]
        public void A_leave_has_no_body()
        {
            var packet = new PacketWriter();

            new GuildLeaveRequest().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }

        [Test]
        public void A_disband_writes_the_password()
        {
            var packet = new PacketWriter();

            new GuildDisbandRequest("pass").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("0005" + "70617373" + "00")));
        }

        [Test]
        public void A_disband_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes("0005" + "70617373" + "00"));

            var request = GuildDisbandRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.Password, Is.EqualTo("pass"));
        }

        [Test]
        public void A_motto_change_writes_the_motto()
        {
            var packet = new PacketWriter();

            new GuildMottoRequest("Yarr").Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("0005" + "59617272" + "00")));
        }

        [Test]
        public void A_motto_change_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes("0005" + "59617272" + "00"));

            var request = GuildMottoRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.Motto, Is.EqualTo("Yarr"));
        }

        [Test]
        public void A_permission_change_writes_the_character_id_and_the_permission()
        {
            var packet = new PacketWriter();

            new GuildPermissionRequest(4, 0x2021).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000004" + "00002021")));
        }

        [Test]
        public void A_permission_change_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes("00000004" + "00002021"));

            var request = GuildPermissionRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.CharacterId, Is.EqualTo(4u));
            Assert.That(request.Permission, Is.EqualTo(0x2021u));
        }
    }
}
