using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildMemberTests
    {
        private const string PinnedNoGuildStartHex = "01" + "00000000" + "00";

        private const string PinnedTestHeader = "00000001" + "0005" + "54657374" + "00" + "0000000F";

        private const string PinnedGm1Row = "01" + "0000000F" + "0004" + "474D3100" + "0001" + "00" + "0009"
                                            + "4372757361646572" + "00" + "0037" + "0001" + "FFFFFFFF";

        private const string PinnedApprovedGm2Row = "01" + "00000010" + "0004" + "474D3200" + "0001" + "00" + "0007"
                                                    + "4E657762696500" + "0028" + "0001" + "00000001";

        private const string PinnedOfflineGm2Row = "00" + "00000010" + "0004" + "474D3200" + "0001" + "00" + "0007"
                                                   + "4E657762696500" + "0028" + "0001" + "00000021";

        private const string CrewHeader = "00000005" + "0005" + "43726577" + "00" + "0000000C";

        private const string T1Row = "01" + "0000000C" + "0003" + "543100" + "0001" + "00" + "0009" + "4368616D70696F6E00"
                                     + "0028" + "0001" + "FFFFFFFF";

        private const string ObserverRow = "00" + "00000004" + "0009" + "4F6273657276657200" + "0001" + "00" + "0007"
                                           + "436C6572696300" + "001E" + "0002" + "00000001";

        [Test]
        public void A_pinned_start_with_no_guild_has_no_header_no_rows_and_page_index_0()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedNoGuildStartHex));

            var start = GuildMemberStart.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(start.Header, Is.Null);
            Assert.That(start.Members, Is.Empty);
            Assert.That(start.PageIndex, Is.Zero);
            Assert.That(start.IsLastPage, Is.True);
        }

        [Test]
        public void A_pinned_start_with_two_members_reads_the_header_and_both_rows()
        {
            var packet = new PacketReader(Hex.Bytes("01" + PinnedTestHeader + PinnedGm1Row + PinnedOfflineGm2Row
                                                    + "00000000" + "02"));

            var start = GuildMemberStart.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(start.Header.GuildId, Is.EqualTo(1));
            Assert.That(start.Header.GuildName, Is.EqualTo("Test"));
            Assert.That(start.Header.LeaderId, Is.EqualTo(15u));
            Assert.That(start.IsLastPage, Is.True);
            Assert.That(start.Members.Select(member => member.Name), Is.EqualTo(new[] { "GM1", "GM2" }));
            Assert.That(start.Members[0].IsOnline, Is.True);
            Assert.That(start.Members[0].Job, Is.EqualTo("Crusader"));
            Assert.That(start.Members[0].Level, Is.EqualTo(55));
            Assert.That(start.Members[0].Permission, Is.EqualTo(uint.MaxValue));
            Assert.That(start.Members[1].IsOnline, Is.False);
            Assert.That(start.Members[1].CharacterId, Is.EqualTo(16u));
            Assert.That(start.Members[1].Permission, Is.EqualTo(0x21u));
        }

        [Test]
        public void A_pinned_add_of_an_approved_applicant_reads_the_row_with_speak_only()
        {
            var packet = new PacketReader(Hex.Bytes("02" + PinnedApprovedGm2Row));

            var add = GuildMemberAdd.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(add.Member.IsOnline, Is.True);
            Assert.That(add.Member.CharacterId, Is.EqualTo(16u));
            Assert.That(add.Member.Name, Is.EqualTo("GM2"));
            Assert.That(add.Member.Job, Is.EqualTo("Newbie"));
            Assert.That(add.Member.Level, Is.EqualTo(40));
            Assert.That(add.Member.Permission, Is.EqualTo(1u));
        }

        [Test]
        public void A_pinned_delete_after_a_kick_reads_the_character_id()
        {
            var packet = new PacketReader(Hex.Bytes("03" + "00000010"));

            var change = GuildMemberChange.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(change.SubType, Is.EqualTo(GuildMemberSubType.Delete));
            Assert.That(change.CharacterId, Is.EqualTo(16u));
        }

        [Test]
        public void A_pinned_permission_change_reads_the_character_id_and_the_permission()
        {
            var packet = new PacketReader(Hex.Bytes("00000010" + "00000021"));

            var permission = GuildMemberPermission.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(permission.CharacterId, Is.EqualTo(16u));
            Assert.That(permission.Permission, Is.EqualTo(0x21u));
        }

        [Test]
        public void A_start_of_one_packet_reads_the_header_and_each_row()
        {
            var packet = new PacketReader(Hex.Bytes("01" + CrewHeader + T1Row + ObserverRow + "00000000" + "02"));

            var start = GuildMemberStart.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(start.Header.GuildId, Is.EqualTo(5));
            Assert.That(start.Header.GuildName, Is.EqualTo("Crew"));
            Assert.That(start.Header.LeaderId, Is.EqualTo(12u));
            Assert.That(start.PageIndex, Is.Zero);
            Assert.That(start.IsLastPage, Is.True);
            Assert.That(start.Members.Select(member => member.CharacterId), Is.EqualTo(new uint[] { 12, 4 }));
        }

        [Test]
        public void A_row_reads_the_online_flag_the_id_the_name_the_motto_the_job_the_level_the_icon_and_the_permission()
        {
            var member = GuildMemberInfo.Read(new PacketReader(Hex.Bytes(T1Row)));

            Assert.That(member.IsOnline, Is.True);
            Assert.That(member.CharacterId, Is.EqualTo(12u));
            Assert.That(member.Name, Is.EqualTo("T1"));
            Assert.That(member.Motto, Is.Empty);
            Assert.That(member.Job, Is.EqualTo("Champion"));
            Assert.That(member.Level, Is.EqualTo(40));
            Assert.That(member.Icon, Is.EqualTo(1));
            Assert.That(member.Permission, Is.EqualTo(uint.MaxValue));
        }

        [Test]
        public void A_start_in_three_packets_reads_20_20_and_4_rows_with_the_header_only_in_the_first()
        {
            var first = Read("01" + CrewHeader + Rows(20) + "00000000" + "14");
            var second = Read("01" + Rows(20) + "00000001" + "14");
            var third = Read("01" + Rows(4) + "00000002" + "04");

            Assert.That(first.Header.GuildId, Is.EqualTo(5));
            Assert.That(second.Header, Is.Null);
            Assert.That(third.Header, Is.Null);
            Assert.That(new[] { first, second, third }.Select(start => start.Members.Count),
                Is.EqualTo(new[] { 20, 20, 4 }));
            Assert.That(new[] { first, second, third }.Select(start => start.PageIndex), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(new[] { first, second, third }.Select(start => start.IsLastPage),
                Is.EqualTo(new[] { false, false, true }));
        }

        [Test]
        public void A_start_that_ends_on_a_full_page_ends_with_a_page_of_0_rows()
        {
            var last = Read("01" + "00000001" + "00");

            Assert.That(last.Header, Is.Null);
            Assert.That(last.Members, Is.Empty);
            Assert.That(last.PageIndex, Is.EqualTo(1));
            Assert.That(last.IsLastPage, Is.True);
        }

        [Test]
        public void A_first_page_of_0_rows_with_a_header_reads_the_header()
        {
            var start = Read("01" + CrewHeader + "00000000" + "00");

            Assert.That(start.Header.GuildName, Is.EqualTo("Crew"));
            Assert.That(start.Members, Is.Empty);
        }

        [TestCase(PinnedNoGuildStartHex)]
        [TestCase("01" + CrewHeader + T1Row + ObserverRow + "00000000" + "02")]
        [TestCase("01" + T1Row + "00000001" + "01")]
        public void A_start_writes_the_same_bytes_that_it_reads(string hex)
        {
            var packet = new PacketWriter();

            Read(hex).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [Test]
        public void A_start_with_more_rows_than_its_count_throws()
        {
            Assert.That(() => Read("01" + CrewHeader + T1Row + ObserverRow + "00000000" + "01"),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_start_with_no_tail_throws()
        {
            Assert.That(() => Read("01" + "0000"), Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void An_add_reads_one_row()
        {
            var packet = new PacketReader(Hex.Bytes("02" + ObserverRow));

            var add = GuildMemberAdd.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(add.Member.IsOnline, Is.False);
            Assert.That(add.Member.CharacterId, Is.EqualTo(4u));
            Assert.That(add.Member.Name, Is.EqualTo("Observer"));
            Assert.That(add.Member.Job, Is.EqualTo("Cleric"));
            Assert.That(add.Member.Level, Is.EqualTo(30));
            Assert.That(add.Member.Permission, Is.EqualTo(1u));
        }

        [TestCase("03", GuildMemberSubType.Delete)]
        [TestCase("04", GuildMemberSubType.Online)]
        [TestCase("05", GuildMemberSubType.Offline)]
        public void A_delete_an_online_and_an_offline_read_the_character_id(string subType, byte expected)
        {
            var packet = new PacketReader(Hex.Bytes(subType + "00000004"));

            var change = GuildMemberChange.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(change.SubType, Is.EqualTo(expected));
            Assert.That(change.CharacterId, Is.EqualTo(4u));
        }

        [Test]
        public void A_stop_has_only_its_sub_type()
        {
            var packet = new PacketReader(Hex.Bytes("06"));

            GuildMemberStop.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase("02" + ObserverRow)]
        [TestCase("04" + "00000004")]
        [TestCase("06")]
        public void Each_sub_type_writes_the_same_bytes_that_it_reads(string hex)
        {
            var packet = new PacketWriter();
            var reader = new PacketReader(Hex.Bytes(hex));

            switch (reader.PeekByte())
            {
                case GuildMemberSubType.Add:
                    GuildMemberAdd.Read(reader).Write(packet);
                    break;
                case GuildMemberSubType.Stop:
                    GuildMemberStop.Read(reader).Write(packet);
                    break;
                default:
                    GuildMemberChange.Read(reader).Write(packet);
                    break;
            }

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [Test]
        public void A_change_with_a_start_sub_type_throws()
        {
            Assert.That(() => GuildMemberChange.Read(new PacketReader(Hex.Bytes("01" + "00000004"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_permission_change_reads_the_character_id_and_the_permission()
        {
            var packet = new PacketReader(Hex.Bytes("00000004" + "00002021"));

            var permission = GuildMemberPermission.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(permission.CharacterId, Is.EqualTo(4u));
            Assert.That(permission.Permission, Is.EqualTo(0x2021u));
        }

        [Test]
        public void A_permission_change_writes_the_same_bytes_that_it_reads()
        {
            var packet = new PacketWriter();

            new GuildMemberPermission(4, 0x2021).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000004" + "00002021")));
        }

        [Test]
        public void A_start_with_no_bytes_throws()
        {
            Assert.That(() => GuildMemberStart.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }

        private static GuildMemberStart Read(string hex)
        {
            return GuildMemberStart.Read(new PacketReader(Hex.Bytes(hex)));
        }

        private static string Rows(int count)
        {
            return string.Concat(Enumerable.Repeat(ObserverRow, count));
        }
    }
}
