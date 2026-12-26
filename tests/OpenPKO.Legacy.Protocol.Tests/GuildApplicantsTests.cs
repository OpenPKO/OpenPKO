using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildApplicantsTests
    {
        private const string CrewGuild = "00000005" + "0005" + "43726577" + "00" + "0005" + "59617272" + "00" + "0003"
                                         + "543100" + "0002" + "0050" + "0000000100000002" + "00000000" + "00000003";

        private const string OdalysRow = "00000007" + "0007" + "4F64616C797300" + "0009" + "4578706C6F72657200" + "001F";

        private const string KestrelRow = "00000008" + "0008" + "4B65737472656C00" + "0007" + "48756E74657200" + "001B";

        [Test]
        public void A_list_reads_the_guild_data_and_each_applicant()
        {
            var packet = new PacketReader(Hex.Bytes(CrewGuild + OdalysRow + KestrelRow + "00000002"));

            var applicants = GuildApplicants.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(applicants.GuildId, Is.EqualTo(5));
            Assert.That(applicants.GuildName, Is.EqualTo("Crew"));
            Assert.That(applicants.Motto, Is.EqualTo("Yarr"));
            Assert.That(applicants.LeaderName, Is.EqualTo("T1"));
            Assert.That(applicants.MemberCount, Is.EqualTo(2));
            Assert.That(applicants.MemberMax, Is.EqualTo(80));
            Assert.That(applicants.Experience, Is.EqualTo(0x1_0000_0002L));
            Assert.That(applicants.DisbandTime, Is.Zero);
            Assert.That(applicants.Level, Is.EqualTo(3));
            Assert.That(applicants.Applicants.Select(applicant => applicant.CharacterId),
                Is.EqualTo(new uint[] { 7, 8 }));
            Assert.That(applicants.Applicants.Select(applicant => applicant.Name),
                Is.EqualTo(new[] { "Odalys", "Kestrel" }));
            Assert.That(applicants.Applicants.Select(applicant => applicant.Job),
                Is.EqualTo(new[] { "Explorer", "Hunter" }));
            Assert.That(applicants.Applicants.Select(applicant => (int)applicant.Level), Is.EqualTo(new[] { 31, 27 }));
        }

        [Test]
        public void A_list_with_no_applicants_ends_with_a_count_of_0()
        {
            var applicants = GuildApplicants.Read(new PacketReader(Hex.Bytes(CrewGuild + "00000000")));

            Assert.That(applicants.Applicants, Is.Empty);
        }

        [TestCase(CrewGuild + "00000000")]
        [TestCase(CrewGuild + OdalysRow + KestrelRow + "00000002")]
        public void A_list_writes_the_same_bytes_that_it_reads(string hex)
        {
            var packet = new PacketWriter();

            GuildApplicants.Read(new PacketReader(Hex.Bytes(hex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [Test]
        public void A_list_whose_count_differs_from_its_rows_throws()
        {
            Assert.That(() => GuildApplicants.Read(new PacketReader(Hex.Bytes(CrewGuild + OdalysRow + "00000002"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_request_has_no_body()
        {
            var packet = new PacketWriter();

            new GuildApplicantsRequest().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }
    }
}
