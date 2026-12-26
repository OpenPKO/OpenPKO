using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class SkillUpgradeRequestTests
    {
        [Test]
        public void A_skill_upgrade_is_the_skill_id_and_the_added_levels()
        {
            var packet = new PacketWriter();
            new SkillUpgradeRequest(200, 1).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00C801")));
        }

        [Test]
        public void A_skill_upgrade_reads_the_skill_id_and_the_added_levels()
        {
            var request = SkillUpgradeRequest.Read(new PacketReader(Hex.Bytes("01DB02")));

            Assert.That(request.SkillId, Is.EqualTo(475));
            Assert.That(request.AddedLevels, Is.EqualTo(2));
        }

        [Test]
        public void A_skill_upgrade_that_runs_out_of_bytes_throws()
        {
            Assert.That(() => SkillUpgradeRequest.Read(new PacketReader(Hex.Bytes("00C8"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
