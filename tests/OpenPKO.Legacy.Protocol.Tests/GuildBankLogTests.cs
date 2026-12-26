using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildBankLogTests
    {
        private const string Header = "00000004" + "0000002A";

        private const string LogAction = "21";

        private const string PageAction = "20";

        private const string EndMark = "0009";

        private const string GoldWithdrawal = "0000" + "00000000674CD6F0" + "00000000001E8480" + "0000" + "0016";

        private const string GoldDeposit = "0001" + "00000000674CD6F1" + "0000000077359400" + "0000" + "86A0";

        private const string ItemWithdrawal = "0002" + "00000000674CD6F2" + "0000000000000737" + "0001" + "0016";

        private const string ItemDeposit = "0003" + "00000000674CD6F3" + "0000000000000BEE" + "0028" + "FFFF";

        // TODO: replace with captured server bytes of a vault log.
        private const string EachKindAsTheServerWriterWritesIt =
            "0004" + GoldWithdrawal + GoldDeposit + ItemWithdrawal + ItemDeposit + EndMark;

        private const string EmptyLog = "0000" + EndMark;

        private const string LastPage = ItemDeposit + ItemWithdrawal + GoldDeposit + EndMark;

        private static readonly string FullPage = string.Concat(Enumerable.Repeat(ItemDeposit, 13));

        [Test]
        public void A_log_has_the_number_of_all_entries_and_the_fields_of_each_kind()
        {
            var packet = new PacketReader(Hex.Bytes(Header + LogAction + EachKindAsTheServerWriterWritesIt));

            var notice = (GuildBankLogNotice)ActionNotice.Read(packet);

            Assert.That(notice.ActionType, Is.EqualTo(33));
            Assert.That(notice.EntryCount, Is.EqualTo(4));
            Assert.That(notice.Page.Entries.Select(entry => entry.Type), Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(notice.Page.Entries.Select(entry => entry.Time),
                Is.EqualTo(new[] { 1_733_089_008, 1_733_089_009, 1_733_089_010, 1_733_089_011 }));
            Assert.That(notice.Page.Entries.Select(entry => entry.Value),
                Is.EqualTo(new[] { 2_000_000, 2_000_000_000, 1_847, 3_054 }));
            Assert.That(notice.Page.Entries.Select(entry => entry.Count), Is.EqualTo(new[] { 0, 0, 1, 40 }));
            Assert.That(notice.Page.Entries.Select(entry => entry.CharacterId),
                Is.EqualTo(new[] { 22, -31_072, 22, -1 }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_log_with_13_entries_has_no_end_mark()
        {
            var packet = new PacketReader(Hex.Bytes(Header + LogAction + "FFFE" + FullPage));

            var notice = (GuildBankLogNotice)ActionNotice.Read(packet);

            Assert.That(notice.EntryCount, Is.EqualTo(65_534));
            Assert.That(notice.Page.Entries, Has.Count.EqualTo(13));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_empty_log_has_the_count_0_and_the_end_mark()
        {
            var packet = new PacketReader(Hex.Bytes(Header + LogAction + EmptyLog));

            var notice = (GuildBankLogNotice)ActionNotice.Read(packet);

            Assert.That(notice.EntryCount, Is.Zero);
            Assert.That(notice.Page.Entries, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(LastPage, 3)]
        [TestCase(EndMark, 0)]
        public void A_log_page_with_fewer_than_13_entries_stops_at_the_end_mark(string body, int entryCount)
        {
            var packet = new PacketReader(Hex.Bytes(Header + PageAction + body));

            var notice = (GuildBankLogPageNotice)ActionNotice.Read(packet);

            Assert.That(notice.ActionType, Is.EqualTo(32));
            Assert.That(notice.Page.Entries, Has.Count.EqualTo(entryCount));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_log_page_reads_no_entry_after_the_thirteenth()
        {
            var packet = new PacketReader(Hex.Bytes(Header + PageAction + FullPage + ItemDeposit));

            var notice = (GuildBankLogPageNotice)ActionNotice.Read(packet);

            Assert.That(notice.Page.Entries, Has.Count.EqualTo(13));
            Assert.That(packet.Remaining, Is.EqualTo(ItemDeposit.Length / 2));
        }

        [TestCase(LogAction + EachKindAsTheServerWriterWritesIt)]
        [TestCase(LogAction + EmptyLog)]
        [TestCase(PageAction + LastPage)]
        public void A_log_writes_back_the_bytes_it_was_read_from(string body)
        {
            AssertWritesBack(body);
        }

        [Test]
        public void A_full_page_writes_no_end_mark()
        {
            AssertWritesBack(LogAction + "000D" + FullPage);
            AssertWritesBack(PageAction + FullPage);
        }

        [Test]
        public void A_log_request_has_no_body()
        {
            AssertRequest(new GuildBankLogRequest(4, 42), LogAction);

            var packet = new PacketReader(Hex.Bytes(Header + LogAction));

            Assert.That(BeginActionRequest.Read(packet), Is.InstanceOf<GuildBankLogRequest>());
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase((ushort)13, "000D")]
        [TestCase((ushort)65_533, "FFFD")]
        public void A_log_page_request_has_the_number_of_entries_that_the_client_has(ushort entryCount, string body)
        {
            AssertRequest(new GuildBankLogPageRequest(4, 42, entryCount), PageAction + body);

            var packet = new PacketReader(Hex.Bytes(Header + PageAction + body));
            var request = (GuildBankLogPageRequest)BeginActionRequest.Read(packet);

            Assert.That(request.EntryCount, Is.EqualTo(entryCount));
            Assert.That(packet.Remaining, Is.Zero);
        }

        private static void AssertWritesBack(string body)
        {
            var bytes = Hex.Bytes(Header + body);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        private static void AssertRequest(BeginActionRequest request, string body)
        {
            var packet = new PacketWriter();

            request.Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(Header + body)));
        }
    }
}
