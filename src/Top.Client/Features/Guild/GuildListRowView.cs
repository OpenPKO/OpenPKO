using System.Globalization;
using Godot;
using Top.Client.Messages.Guild.Data;
using Top.Client.UI;

namespace Top.Client.Features.Guild;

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
