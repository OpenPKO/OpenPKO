using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildInfoTests
    {
        private const string InfoBytes = "0000000C" + "00000005" + "0005" + "43726577" + "00" + "0005" + "59617272" + "00"
                                         + "00000002";

        [Test]
        public void A_guild_info_reads_the_world_id_the_guild_id_the_name_the_motto_and_the_permission()
        {
            var packet = new PacketReader(Hex.Bytes(InfoBytes));

            var info = GuildInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.WorldId, Is.EqualTo(12u));
            Assert.That(info.GuildId, Is.EqualTo(5));
            Assert.That(info.GuildName, Is.EqualTo("Crew"));
            Assert.That(info.GuildMotto, Is.EqualTo("Yarr"));
            Assert.That(info.GuildPermission, Is.EqualTo(2));
        }

        [Test]
        public void A_guild_info_writes_the_same_bytes_that_it_reads()
        {
            var packet = new PacketWriter();
            new GuildInfo(12, 5, "Crew", "Yarr", 2).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(InfoBytes)));
        }
    }
}
