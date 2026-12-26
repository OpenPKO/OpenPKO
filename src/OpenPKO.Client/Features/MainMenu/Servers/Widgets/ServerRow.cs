using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.MainMenu.Lists;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.MainMenu.Servers.Widgets;

public partial class ServerRow : ConfirmListRow
{
    [Signal]
    public delegate void EditPressedEventHandler();

    [Signal]
    public delegate void RemovePressedEventHandler();

    [Export] public Label AddressLabel { get; set; } = null!;

    [Export] public Label DetailLabel { get; set; } = null!;

    [Export] public Button EditButton { get; set; } = null!;

    [Export] public Button RemoveButton { get; set; } = null!;

    private Localizer _localizer = null!;

    public ServerEntry Entry { get; private set; } = null!;

    public void Setup(ServerEntry entry, ButtonGroup group, DateTime now, Localizer localizer)
    {
        Entry = entry;
        _localizer = localizer;

        Row.ButtonGroup = group;

        TitleLabel.Text = entry.Name;
        AddressLabel.Text = entry.Address;

        BindDetail(entry, now, localizer);
    }

    public override void _Ready()
    {
        base._Ready();

        EditButton.Pressed += () => EmitSignal(SignalName.EditPressed);
        RemoveButton.Pressed += () => EmitSignal(SignalName.RemovePressed);

        Row.FocusNeighborRight = Row.GetPathTo(EditButton);
        EditButton.FocusNeighborLeft = EditButton.GetPathTo(Row);
        EditButton.FocusNeighborRight = EditButton.GetPathTo(RemoveButton);
        RemoveButton.FocusNeighborLeft = RemoveButton.GetPathTo(EditButton);
    }

    public void AskToRemove()
    {
        Ask(_localizer.Text("main-menu.servers.remove-question",
            new Dictionary<string, object> { ["name"] = Entry.Name }));
    }

    private void BindDetail(ServerEntry entry, DateTime now, Localizer localizer)
    {
        int count = entry.Accounts.Count;

        if (count == 0)
        {
            localizer.Bind(DetailLabel, Label.PropertyName.Text, "main-menu.servers.not-played");

            return;
        }

        if (entry.LastLogin is not { } lastLogin)
        {
            localizer.Bind(DetailLabel, Label.PropertyName.Text, "main-menu.servers.account-count",
                () => new Dictionary<string, object> { ["count"] = count });

            return;
        }

        var time = RelativeTime.Describe(lastLogin, now);

        localizer.Bind(DetailLabel, Label.PropertyName.Text, "main-menu.servers.played",
            () => new Dictionary<string, object> { ["count"] = count, ["time"] = localizer.Text(time) });
    }
}
