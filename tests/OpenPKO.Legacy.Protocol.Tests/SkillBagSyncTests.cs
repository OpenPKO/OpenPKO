using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class SkillBagSyncTests
    {
        private const string Character = "00000BB9";

        private const string SkillBagOfTheEnterMapCapture =
            "001C00000900190001000000000000000000000000001C0101000000000000000000000000001D0001000000000000000000" +
            "000000001E0001000000000000000000000000001F0001000000000000000000000000002200010000000000000000000000" +
            "00002300010000000000000000000000000026000100000000000000000000000001DB0101000700000000000027100000";

        private const string SkillBagSyncHex = Character + SkillBagOfTheEnterMapCapture;

        [Test]
        public void A_skill_bag_sync_names_the_character_the_default_skill_and_the_skills()
        {
            var packet = new PacketReader(Hex.Bytes(SkillBagSyncHex));

            var sync = SkillBagSync.Read(packet);

            Assert.That(sync.WorldId, Is.EqualTo(0xBB9));
            Assert.That(sync.DefaultSkillId, Is.EqualTo(28));
            Assert.That(sync.SyncType, Is.Zero);
            Assert.That(sync.Skills.Select(slot => slot.Id),
                Is.EqualTo(new short[] { 25, 28, 29, 30, 31, 34, 35, 38, 475 }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_bag_sync_writes_back_the_bytes_it_was_read_from()
        {
            var packet = new PacketWriter();

            SkillBagSync.Read(new PacketReader(Hex.Bytes(SkillBagSyncHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SkillBagSyncHex)));
        }

        [Test]
        public void A_skill_bag_sync_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => SkillBagSync.Read(new PacketReader(Hex.Bytes(SkillBagSyncHex[..^2]))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
