using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildWarWindow : WindowFrame
{
    private readonly List<GuildWarRankRow> _rows = [];

    private Localizer _localizer = null!;

    private GuildWar? _war;

    private int _pendingRank;

    private int _pendingBid;

    private int? _faultyBid;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void BidRequestedEventHandler(int rank, int bid);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    [Export] public QuantityPopup QuantityPopup { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public MessagePopup FaultPopup { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        QuantityPopup.Confirmed += ConfirmBid;
        FaultPopup.PopupHide += ReopenBid;
        ConfirmPopup.Confirmed += () => EmitSignal(SignalName.BidRequested, _pendingRank, _pendingBid);
        VisibilityChanged += ClosePopupsOnHide;
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void ShowWar(GuildWar war)
    {
        _war = war;

        while (_rows.Count < war.Ranks.Count)
        {
            _rows.Add(AddRow());
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            var rank = war.Ranks[index];
            var faultKey = war.FindRankFaultKey(rank.Rank);
            var shownBid = rank.IsHeld ? rank.Bid : war.FindSmallestBid(rank.Rank);
            var faultText = faultKey != null ? FindFaultText(faultKey, rank.Rank) : null;

            _rows[index].FillRank(rank, shownBid, war.CanBid, faultText);
        }

        Show();
    }

    private GuildWarRankRow AddRow()
    {
        var row = RowScene.Instantiate<GuildWarRankRow>();

        row.Setup(_localizer);
        row.BidButton.Pressed += () => OpenBid(row.Rank);
        Rows.AddChild(row);

        return row;
    }

    private void OpenBid(int rank)
    {
        if (_war is not { CanBid: true } war || war.FindRankFaultKey(rank) != null)
        {
            return;
        }

        _pendingRank = rank;

        OpenQuantityPopup(war.FindSmallestBid(rank));
    }

    private void OpenQuantityPopup(int bid)
    {
        var smallestBid = _war?.FindSmallestBid(_pendingRank) ?? 0;

        QuantityPopup.Open(_localizer.Text("guild.war.bid.title", RankArguments(_pendingRank)),
            _localizer.Text("guild.war.bid.message",
                new Dictionary<string, object> { ["bid"] = FormatGold(smallestBid) }),
            _localizer.Text("guild.war.bid.confirm"), bid, int.MaxValue, false, 0);
    }

    private void ReopenBid()
    {
        if (_faultyBid is not { } bid || !Visible)
        {
            return;
        }

        _faultyBid = null;
        OpenQuantityPopup(bid);
    }

    private void ConfirmBid(int bid)
    {
        if (_war is not { } war)
        {
            return;
        }

        var rank = _pendingRank;

        if (war.FindBidFaultKey(rank, bid) is { } faultKey)
        {
            _faultyBid = bid;
            FaultPopup.Open(_localizer.Text("guild.war.bid.title", RankArguments(rank)),
                FindFaultText(faultKey, rank));

            return;
        }

        var target = war.Ranks[rank - 1];
        var arguments = new Dictionary<string, object>
        {
            ["bid"] = FormatGold(bid), ["rank"] = GuildWarRankRow.FormatRank(rank), ["guild"] = target.HolderGuildName
        };

        _pendingBid = bid;

        ConfirmPopup.Open(_localizer.Text("guild.war.confirm.title"),
            _localizer.Text(target.IsHeld ? "guild.war.confirm.challenge" : "guild.war.confirm.claim", arguments),
            _localizer.Text("guild.war.bid.confirm"), false);
    }

    private string FindFaultText(string faultKey, int rank)
    {
        return _localizer.Text(faultKey, new Dictionary<string, object>
        {
            ["bid"] = FormatGold(_war?.FindSmallestBid(rank) ?? 0), ["limit"] = FormatGold(GuildWar.BidLimit)
        });
    }

    private static Dictionary<string, object> RankArguments(int rank)
    {
        return new Dictionary<string, object> { ["rank"] = GuildWarRankRow.FormatRank(rank) };
    }

    private static string FormatGold(int gold)
    {
        return gold.ToString("N0", CultureInfo.InvariantCulture);
    }

    private void ClosePopupsOnHide()
    {
        if (Visible)
        {
            return;
        }

        _faultyBid = null;
        QuantityPopup.Hide();
        FaultPopup.Hide();
        ConfirmPopup.Hide();
    }
}
