using System.Globalization;
using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildMemberRow : PressablePanel
{
    [Signal]
    public delegate void MenuRequestedEventHandler(uint characterId, Vector2 position);

    [Export] public GuildOnlineIndicator OnlineIndicator { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Control LeaderMark { get; set; } = null!;

    [Export] public Label PlayerLabel { get; set; } = null!;

    [Export] public Label JobLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    public GuildRow Row { get; private set; } = null!;

    public void FillRow(GuildRow row, bool isOnlineStateShown)
    {
        Row = row;

        var isDim = isOnlineStateShown && !row.IsOnline;

        OnlineIndicator.IsOnline = row.IsOnline;
        OnlineIndicator.Modulate = isOnlineStateShown ? Colors.White : Colors.Transparent;
        NameLabel.Text = row.Name;
        NameLabel.ThemeTypeVariation = isDim ? GuildWindowStyle.OfflineRowName : GuildWindowStyle.RowName;
        LeaderMark.Visible = row.IsLeader;
        PlayerLabel.Visible = row.IsPlayer;
        JobLabel.Text = row.Job;
        JobLabel.ThemeTypeVariation = isDim ? GuildWindowStyle.OfflineRowDetail : GuildWindowStyle.RowDetail;
        LevelLabel.Text = row.Level.ToString(CultureInfo.InvariantCulture);
        LevelLabel.ThemeTypeVariation = isDim ? GuildWindowStyle.OfflineRowLevel : GuildWindowStyle.RowLevel;
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click)
        {
            AcceptEvent();
            EmitSignal(SignalName.MenuRequested, Row.CharacterId, click.GlobalPosition);
        }
    }
}
