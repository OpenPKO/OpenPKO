using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class SkillStateNoticeTests
    {
        private const string PinnedStealthHex =
            "0000000F" + "02FC774B" + "01" + "2B" + "01" + "00000015" + "02FC73A7";

        private const string PinnedStealthEndHex = "0000000F" + "02FC7DB7" + "00";

        private const string StealthAndShield =
            "0000000B" + "0012D687" + "02" + "2B" + "01" + "0000001E" + "0012D600" + "53" + "03" + "00000000" +
            "00000000";

        [Test]
        public void A_pinned_stealth_sync_carries_the_state_its_duration_in_seconds_and_its_start_time()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedStealthHex));

            var notice = SkillStateNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(15));
            Assert.That(notice.ServerTime, Is.EqualTo(0x02FC774Bu));
            Assert.That(notice.States.Select(state => (state.Id, state.Level, state.Duration, state.StartTime)),
                Is.EqualTo(new[] { ((byte)43, (byte)1, 21, 0x02FC73A7u) }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_sync_after_the_last_state_ends_has_no_states()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedStealthEndHex));

            Assert.That(SkillStateNotice.Read(packet).States, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_state_sync_names_the_character_the_server_time_and_each_state_with_its_times()
        {
            var packet = new PacketReader(Hex.Bytes(StealthAndShield));

            var notice = SkillStateNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(11));
            Assert.That(notice.ServerTime, Is.EqualTo(1234567));
            Assert.That(notice.States.Select(state => (state.Id, state.Level, state.Duration, state.StartTime)),
                Is.EqualTo(new[] { ((byte)43, (byte)1, 30, 1234432u), ((byte)83, (byte)3, 0, 0u) }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_state_sync_with_no_states_has_an_empty_list()
        {
            var notice = SkillStateNotice.Read(new PacketReader(Hex.Bytes("0000000B" + "0012D687" + "00")));

            Assert.That(notice.States, Is.Empty);
        }

        [Test]
        public void A_state_sync_reads_a_server_time_above_the_signed_range_as_unsigned()
        {
            var notice = SkillStateNotice.Read(new PacketReader(Hex.Bytes("0000000B" + "F0000000" + "00")));

            Assert.That(notice.ServerTime, Is.EqualTo(0xF0000000u));
        }

        [TestCase(PinnedStealthHex)]
        [TestCase(PinnedStealthEndHex)]
        [TestCase(StealthAndShield)]
        public void A_state_sync_writes_back_the_bytes_it_was_read_from(string hex)
        {
            var bytes = Hex.Bytes(hex);
            var packet = new PacketWriter();

            SkillStateNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_state_sync_that_runs_out_of_bytes_throws()
        {
            Assert.That(() => SkillStateNotice.Read(new PacketReader(Hex.Bytes(StealthAndShield[..^2]))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
