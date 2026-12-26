using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildListWindow : WindowFrame
{
    private readonly List<GuildListRowView> _rows = [];

    private IReadOnlyList<GuildListRow> _guilds = [];

    private GuildListOrder _order = GuildListOrder.Opening;

    private int? _selectedGuildId;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void ApplyRequestedEventHandler(int guildId);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Button GuildNameHeading { get; set; } = null!;

    [Export] public Button LeaderHeading { get; set; } = null!;

    [Export] public Button MemberCountHeading { get; set; } = null!;

    [Export] public GuildSortArrows GuildNameArrows { get; set; } = null!;

    [Export] public GuildSortArrows LeaderArrows { get; set; } = null!;

    [Export] public GuildSortArrows MemberCountArrows { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public Label EmptyLabel { get; set; } = null!;

    [Export] public Button ApplyButton { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    public string AppliedGuildName { get; private set; } = string.Empty;

    private GuildListRow? SelectedGuild => _guilds.FirstOrDefault(guild => guild.GuildId == _selectedGuildId);

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        GuildNameHeading.Pressed += () => Sort(GuildListColumn.GuildName);
        LeaderHeading.Pressed += () => Sort(GuildListColumn.LeaderName);
        MemberCountHeading.Pressed += () => Sort(GuildListColumn.MemberCount);
        ApplyButton.Pressed += Apply;
    }

    public void ShowGuilds(IReadOnlyList<GuildListRow> guilds)
    {
        _guilds = guilds;
        _order = GuildListOrder.Opening;
        _selectedGuildId = null;
        Note = guilds.Count.ToString(CultureInfo.InvariantCulture);

        Show();
        ShowRows();
    }

    private void ShowRows()
    {
        var guilds = _order.Sort(_guilds);

        while (_rows.Count < guilds.Count)
        {
            _rows.Add(AddRow());
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            var row = _rows[index];

            row.Visible = index < guilds.Count;

            if (index < guilds.Count)
            {
                row.FillRow(guilds[index]);
                row.SetPressedNoSignal(guilds[index].GuildId == _selectedGuildId);
            }
        }

        EmptyLabel.Visible = guilds.Count == 0;
        ApplyButton.Disabled = SelectedGuild == null;
        MarkHeading(GuildNameHeading, GuildNameArrows, GuildListColumn.GuildName);
        MarkHeading(LeaderHeading, LeaderArrows, GuildListColumn.LeaderName);
        MarkHeading(MemberCountHeading, MemberCountArrows, GuildListColumn.MemberCount);
    }

    private void MarkHeading(Button heading, GuildSortArrows arrows, GuildListColumn column)
    {
        var isSorted = _order.Column == column;

        heading.ThemeTypeVariation = isSorted ? GuildWindowStyle.SortedHeading : GuildWindowStyle.Heading;
        arrows.IsDescending = isSorted ? _order.IsDescending : null;
    }

    private void Sort(GuildListColumn column)
    {
        _order = _order.Toggle(column);

        ShowRows();
    }

    private void Select(GuildListRowView row)
    {
        _selectedGuildId = row.Guild.GuildId;

        ShowRows();
    }

    private void Apply()
    {
        if (SelectedGuild is not { } guild)
        {
            return;
        }

        AppliedGuildName = guild.GuildName;

        EmitSignal(SignalName.ApplyRequested, guild.GuildId);
    }

    private GuildListRowView AddRow()
    {
        var row = RowScene.Instantiate<GuildListRowView>();

        row.Pressed += () => Select(row);
        Rows.AddChild(row);

        return row;
    }
}
