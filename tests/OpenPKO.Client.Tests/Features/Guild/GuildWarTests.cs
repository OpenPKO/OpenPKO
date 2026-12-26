using NUnit.Framework;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Tests.Features.Guild;

public class GuildWarTests
{
    private const string OwnGuild = "Crew";

    [Test]
    public void A_closed_rank_refuses_a_bid_before_each_other_check()
    {
        var war = Leader(Held(1, "Iron Tide", OwnGuild, 6_000_000, isClosed: true), Empty(2), Empty(3));

        Assert.That(war.FindBidFaultKey(1, 7_000_000), Is.EqualTo("guild.war.fault.closed"));
    }

    [Test]
    public void An_empty_rank_refuses_a_bid_when_the_own_guild_holds_a_rank()
    {
        var war = Leader(Empty(1), Held(2, OwnGuild, "", 3_000_000), Empty(3));

        Assert.That(war.FindRankFaultKey(1), Is.EqualTo("guild.war.fault.guild-holds-rank"));
    }

    [Test]
    public void A_held_rank_refuses_a_bid_when_the_own_guild_holds_it()
    {
        var war = Leader(Empty(1), Held(2, OwnGuild, "", 3_000_000), Empty(3));

        Assert.That(war.FindRankFaultKey(2), Is.EqualTo("guild.war.fault.guild-holds-this-rank"));
    }

    [Test]
    public void A_held_rank_refuses_a_bid_when_the_own_guild_holds_a_rank_above_it()
    {
        var war = Leader(Held(1, OwnGuild, "", 5_000_000), Held(2, "Iron Tide", "", 3_000_000), Empty(3));

        Assert.That(war.FindRankFaultKey(2), Is.EqualTo("guild.war.fault.guild-holds-higher-rank"));
    }

    [Test]
    public void A_held_rank_above_the_rank_of_the_own_guild_takes_a_bid()
    {
        var war = Leader(Held(1, "Iron Tide", "", 5_000_000), Held(2, OwnGuild, "", 3_000_000), Empty(3));

        Assert.That(war.FindRankFaultKey(1), Is.Null);
    }

    [Test]
    public void A_held_rank_refuses_a_bid_when_the_own_guild_is_its_challenger()
    {
        var war = Leader(Held(1, "Iron Tide", OwnGuild, 6_000_000), Empty(2), Empty(3));

        Assert.That(war.FindRankFaultKey(1), Is.EqualTo("guild.war.fault.guild-is-challenger"));
    }

    [Test]
    public void A_player_with_no_guild_is_not_the_challenger_of_a_rank_with_no_challenger()
    {
        var war = new GuildWar(new GuildWarRanksReceivedEvent(true, [Held(1, "Iron Tide", "", 5_000_000), Empty(2),
            Empty(3)]), string.Empty);

        Assert.That(war.FindRankFaultKey(1), Is.Null);
    }

    [TestCase(1, 5_000_000)]
    [TestCase(2, 3_000_000)]
    [TestCase(3, 1_000_000)]
    public void The_smallest_bid_of_an_empty_rank_is_its_first_bid(int rank, int expected)
    {
        var war = Leader(Empty(1), Empty(2), Empty(3));

        Assert.That(war.FindSmallestBid(rank), Is.EqualTo(expected));
    }

    [Test]
    public void The_smallest_bid_of_a_held_rank_is_the_current_bid_plus_50000()
    {
        var war = Leader(Held(1, "Iron Tide", "Black Sails", 6_200_000), Empty(2), Empty(3));

        Assert.That(war.FindSmallestBid(1), Is.EqualTo(6_250_000));
    }

    [TestCase(3, 999_999, "guild.war.fault.bid-too-low")]
    [TestCase(3, 1_000_000, null)]
    [TestCase(1, 6_249_999, "guild.war.fault.bid-too-low")]
    [TestCase(1, 6_250_000, null)]
    [TestCase(1, 1_999_999_999, null)]
    [TestCase(1, 2_000_000_000, "guild.war.fault.bid-too-high")]
    public void A_bid_below_the_smallest_bid_or_at_the_limit_fails_the_check(int rank, int bid,
        string? expected)
    {
        var war = Leader(Held(1, "Iron Tide", "Black Sails", 6_200_000), Empty(2), Empty(3));

        Assert.That(war.FindBidFaultKey(rank, bid), Is.EqualTo(expected));
    }

    [Test]
    public void A_bid_on_an_empty_rank_claims_it()
    {
        var war = Leader(Empty(1), Empty(2), Empty(3));

        Assert.That(war.CreateBid(3, 1_000_000), Is.EqualTo(new ClaimGuildWarRankCommand(3, 1_000_000)));
    }

    [Test]
    public void A_bid_on_a_held_rank_challenges_it()
    {
        var war = Leader(Held(1, "Iron Tide", "Black Sails", 6_200_000), Empty(2), Empty(3));

        Assert.That(war.CreateBid(1, 6_250_000), Is.EqualTo(new ChallengeGuildWarRankCommand(1, 6_250_000)));
    }

    [Test]
    public void A_bid_that_fails_a_check_creates_no_command()
    {
        var war = Leader(Empty(1), Empty(2), Empty(3));

        Assert.That(war.CreateBid(1, 4_999_999), Is.Null);
    }

    [Test]
    public void A_player_that_is_not_a_guild_leader_cannot_bid()
    {
        var war = new GuildWar(new GuildWarRanksReceivedEvent(false, [Empty(1), Empty(2), Empty(3)]), OwnGuild);

        Assert.That(war.CanBid, Is.False);
        Assert.That(war.CreateBid(1, 5_000_000), Is.Null);
    }

    private static GuildWar Leader(GuildWarRank first, GuildWarRank second, GuildWarRank third)
    {
        return new GuildWar(new GuildWarRanksReceivedEvent(true, [first, second, third]), OwnGuild);
    }

    private static GuildWarRank Empty(int rank)
    {
        return GuildWarRank.Empty(rank);
    }

    private static GuildWarRank Held(int rank, string holder, string challenger, int bid, bool isClosed = false)
    {
        return new GuildWarRank(rank, true, isClosed, holder, challenger, bid);
    }
}
