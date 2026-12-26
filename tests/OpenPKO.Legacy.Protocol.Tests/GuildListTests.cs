using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildListTests
    {
        private const string CrewRow = "00000005" + "0005" + "43726577" + "00" + "0005" + "59617272" + "00" + "0003"
                                       + "543100" + "0002" + "0000000100000002";

        [Test]
        public void A_last_page_reads_each_guild_and_ends_with_a_four_byte_count()
        {
            var packet = new PacketReader(Hex.Bytes(CrewRow + "00000001"));

            var page = GuildListPage.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(page.IsLastPage, Is.True);
            var guild = page.Entries.Single();
            Assert.That(guild.GuildId, Is.EqualTo(5));
            Assert.That(guild.GuildName, Is.EqualTo("Crew"));
            Assert.That(guild.Motto, Is.EqualTo("Yarr"));
            Assert.That(guild.LeaderName, Is.EqualTo("T1"));
            Assert.That(guild.MemberCount, Is.EqualTo(2));
            Assert.That(guild.Experience, Is.EqualTo(0x1_0000_0002L));
        }

        [Test]
        public void A_full_page_of_20_guilds_ends_with_a_one_byte_count_and_is_not_the_last()
        {
            var packet = new PacketReader(Hex.Bytes(string.Concat(Enumerable.Repeat(CrewRow, 20)) + "14"));

            var page = GuildListPage.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(page.Entries, Has.Count.EqualTo(20));
            Assert.That(page.IsLastPage, Is.False);
        }

        [Test]
        public void A_page_with_no_guilds_is_the_last()
        {
            var page = GuildListPage.Read(new PacketReader(Hex.Bytes("00000000")));

            Assert.That(page.Entries, Is.Empty);
            Assert.That(page.IsLastPage, Is.True);
        }

        [TestCase("00000000")]
        [TestCase(CrewRow + "00000001")]
        public void A_page_writes_the_same_bytes_that_it_reads(string hex)
        {
            var packet = new PacketWriter();

            GuildListPage.Read(new PacketReader(Hex.Bytes(hex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [Test]
        public void A_full_page_writes_the_same_bytes_that_it_reads()
        {
            var hex = string.Concat(Enumerable.Repeat(CrewRow, 20)) + "14";
            var packet = new PacketWriter();

            GuildListPage.Read(new PacketReader(Hex.Bytes(hex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [TestCase(CrewRow + "01")]
        [TestCase(CrewRow + "0000000201")]
        [TestCase("")]
        public void A_page_whose_count_does_not_agree_with_its_guilds_throws(string hex)
        {
            Assert.That(() => GuildListPage.Read(new PacketReader(Hex.Bytes(hex))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void An_apply_writes_the_guild_id()
        {
            var packet = new PacketWriter();

            new GuildApplyRequest(5).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000005")));
        }

        [Test]
        public void An_apply_confirm_ask_reads_the_name_of_the_pending_guild()
        {
            var packet = new PacketReader(Hex.Bytes("0005" + "43726577" + "00"));

            var notice = GuildApplyConfirmAskNotice.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(notice.PendingGuildName, Is.EqualTo("Crew"));
        }

        [TestCase(true, "01")]
        [TestCase(false, "00")]
        public void An_apply_confirm_answer_writes_1_for_confirm_and_0_for_cancel(bool isConfirmed, string hex)
        {
            var packet = new PacketWriter();

            new GuildApplyConfirmAnswerRequest(isConfirmed).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }
    }
}
