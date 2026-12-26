using System.Globalization;
using Godot;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildListRowView : PressablePanel
{
    [Export] public Label GuildNameLabel { get; set; } = null!;

    [Export] public Label MottoLabel { get; set; } = null!;

    [Export] public Label LeaderLabel { get; set; } = null!;

    [Export] public Label MemberCountLabel { get; set; } = null!;

    public GuildListRow Guild { get; private set; } = null!;

    public void FillRow(GuildListRow guild)
    {
        Guild = guild;

        GuildNameLabel.Text = guild.GuildName;
        MottoLabel.Text = guild.Motto;
        LeaderLabel.Text = guild.LeaderName;
        MemberCountLabel.Text = guild.MemberCount.ToString(CultureInfo.InvariantCulture);
    }
}
