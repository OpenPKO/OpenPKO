using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Features.Guild;

public class GuildWar
{
    public const int MinimumRaise = 50_000;

    public const int BidLimit = 2_000_000_000;

    private static readonly int[] FirstBids = [5_000_000, 3_000_000, 1_000_000];

    private readonly string _guildName;

    public GuildWar(GuildWarRanksReceivedEvent received, string guildName)
    {
        CanBid = received.IsLeader;
        Ranks = received.Ranks;
        _guildName = guildName;
    }

    public bool CanBid { get; }

    public IReadOnlyList<GuildWarRank> Ranks { get; }

    private int? OwnRank => Ranks.FirstOrDefault(rank => rank.IsHeld && IsOwnGuild(rank.HolderGuildName))?.Rank;

    public string? FindRankFaultKey(int rank)
    {
        var target = RankOf(rank);

        if (target.IsClosed)
        {
            return "guild.war.fault.closed";
        }

        if (!target.IsHeld)
        {
            return OwnRank != null ? "guild.war.fault.guild-holds-rank" : null;
        }

        if (OwnRank == rank)
        {
            return "guild.war.fault.guild-holds-this-rank";
        }

        if (OwnRank < rank)
        {
            return "guild.war.fault.guild-holds-higher-rank";
        }

        return IsOwnGuild(target.ChallengerGuildName) ? "guild.war.fault.guild-is-challenger" : null;
    }

    public string? FindBidFaultKey(int rank, int bid)
    {
        if (FindRankFaultKey(rank) is { } faultKey)
        {
            return faultKey;
        }

        if (bid < FindSmallestBid(rank))
        {
            return "guild.war.fault.bid-too-low";
        }

        return bid >= BidLimit ? "guild.war.fault.bid-too-high" : null;
    }

    public int FindSmallestBid(int rank)
    {
        var target = RankOf(rank);

        return target.IsHeld ? target.Bid + MinimumRaise : FirstBids[rank - 1];
    }

    public IServerCommand? CreateBid(int rank, int bid)
    {
        if (!CanBid || FindBidFaultKey(rank, bid) != null)
        {
            return null;
        }

        return RankOf(rank).IsHeld
            ? new ChallengeGuildWarRankCommand(rank, bid)
            : new ClaimGuildWarRankCommand(rank, bid);
    }

    private GuildWarRank RankOf(int rank)
    {
        return Ranks[rank - 1];
    }

    private bool IsOwnGuild(string guildName)
    {
        return _guildName.Length > 0 && guildName == _guildName;
    }
}
