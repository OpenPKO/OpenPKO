using System.Globalization;
using Godot;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildWarRankRow : HBoxContainer
{
    private static readonly string[] RankNumerals = ["I", "II", "III"];

    private Localizer _localizer = null!;

    [Export] public Label RankLabel { get; set; } = null!;

    [Export] public Label HolderLabel { get; set; } = null!;

    [Export] public Label ChallengerLabel { get; set; } = null!;

    [Export] public Label FirstBidLabel { get; set; } = null!;

    [Export] public Label BidLabel { get; set; } = null!;

    [Export] public Button BidButton { get; set; } = null!;

    [Export] public Label ClosedLabel { get; set; } = null!;

    public int Rank { get; private set; }

    public static string FormatRank(int rank)
    {
        return RankNumerals[rank - 1];
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void FillRank(GuildWarRank rank, int shownBid, bool canBid, string? faultText)
    {
        Rank = rank.Rank;
        RankLabel.Text = FormatRank(rank.Rank);

        FillName(HolderLabel, rank.HolderGuildName, "guild.war.no-holder", rank.IsClosed);
        FillName(ChallengerLabel, rank.ChallengerGuildName, "guild.war.no-challenger", rank.IsClosed);

        FirstBidLabel.Visible = !rank.IsHeld;
        BidLabel.Text = shownBid.ToString("N0", CultureInfo.InvariantCulture);

        ClosedLabel.Visible = rank.IsClosed;
        BidButton.Visible = canBid && !rank.IsClosed;
        BidButton.Disabled = faultText != null;
        BidButton.TooltipText = faultText ?? string.Empty;
    }

    private void FillName(Label label, string guildName, string emptyKey, bool isClosed)
    {
        var isEmpty = guildName.Length == 0;

        label.Text = isEmpty ? _localizer.Text(emptyKey) : guildName;
        label.ThemeTypeVariation = isEmpty
            ? GuildWindowStyle.EmptyWarName
            : isClosed
                ? GuildWindowStyle.ClosedWarName
                : GuildWindowStyle.WarName;
    }
}
