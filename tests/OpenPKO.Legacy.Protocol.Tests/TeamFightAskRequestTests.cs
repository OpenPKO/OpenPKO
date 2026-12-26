using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TeamFightAskRequestTests
    {
        private const byte MonomerType = 2;

        [Test]
        public void A_team_fight_ask_is_the_type_the_target_world_id_and_the_target_handle()
        {
            var packet = new PacketWriter();
            new TeamFightAskRequest(MonomerType, 0xB00028CA, 67108867).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("02" + "B00028CA" + "04000003")));
        }

        [Test]
        public void A_team_fight_ask_reads_the_fields_in_the_write_order()
        {
            var request = TeamFightAskRequest.Read(new PacketReader(Hex.Bytes("01" + "0000002A" + "00000007")));

            Assert.That(request.Type, Is.EqualTo(1));
            Assert.That(request.TargetWorldId, Is.EqualTo(42u));
            Assert.That(request.TargetHandle, Is.EqualTo(7u));
        }

        [Test]
        public void A_team_fight_ask_with_no_handle_throws()
        {
            Assert.That(
                () => TeamFightAskRequest.Read(new PacketReader(Hex.Bytes("01" + "0000002A"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
