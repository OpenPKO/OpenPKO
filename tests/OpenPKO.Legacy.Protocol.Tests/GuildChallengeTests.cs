using System;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildChallengeTests
    {
        private const string PinnedLeaderWithThreeEmptyRanksHex = "01" + "00" + "00" + "00";

        private const string CrewHoldsRankTwoHex = "00" + "00" + "02" + "00" + "0005" + "43726577" + "00" + "000100"
                                                   + "002DC6C0" + "00";

        [Test]
        public void A_pinned_list_for_a_leader_has_three_empty_ranks()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedLeaderWithThreeEmptyRanksHex));

            var list = GuildChallengeList.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(list.IsLeader, Is.True);
            Assert.That(list.Entries.Select(entry => entry.Rank), Is.EqualTo(new byte[] { 0, 0, 0 }));
        }

        [Test]
        public void A_rank_with_a_holder_and_no_challenger_reads_the_closed_flag_the_names_and_the_bid()
        {
            var packet = new PacketReader(Hex.Bytes(CrewHoldsRankTwoHex));

            var list = GuildChallengeList.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(list.IsLeader, Is.False);
            var entry = list.Entries[1];
            Assert.That(entry.Rank, Is.EqualTo(2));
            Assert.That(entry.IsClosed, Is.False);
            Assert.That(entry.HolderGuildName, Is.EqualTo("Crew"));
            Assert.That(entry.ChallengerGuildName, Is.Empty);
            Assert.That(entry.Bid, Is.EqualTo(3_000_000));
            Assert.That(list.Entries[0].Rank, Is.Zero);
            Assert.That(list.Entries[2].Rank, Is.Zero);
        }

        [Test]
        public void A_list_with_no_fields_from_the_bid_script_is_three_empty_ranks_for_no_leader()
        {
            var list = GuildChallengeList.Read(new PacketReader([]));

            Assert.That(list.IsLeader, Is.False);
            Assert.That(list.Entries.Select(entry => entry.Rank), Is.EqualTo(new byte[] { 0, 0, 0 }));
        }

        [TestCase(PinnedLeaderWithThreeEmptyRanksHex)]
        [TestCase(CrewHoldsRankTwoHex)]
        public void A_list_writes_the_same_bytes_that_it_reads(string hex)
        {
            var packet = new PacketWriter();

            GuildChallengeList.Read(new PacketReader(Hex.Bytes(hex))).Write(packet);

            Assert.That(Convert.ToHexString(packet.ToArray()), Is.EqualTo(hex));
        }

        [Test]
        public void A_challenge_writes_the_rank_byte_and_the_four_byte_bid()
        {
            var packet = new PacketWriter();

            new GuildChallengeRequest(1, 6_250_000).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("01" + "005F5E10")));
        }

        [Test]
        public void A_rank_claim_writes_the_rank_byte_and_the_four_byte_bid()
        {
            var packet = new PacketWriter();

            new GuildRankClaimRequest(3, 1_000_000).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("03" + "000F4240")));
        }
    }
}
