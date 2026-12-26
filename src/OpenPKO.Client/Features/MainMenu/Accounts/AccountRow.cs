using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.MainMenu.Lists;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.MainMenu.Accounts;

public partial class AccountRow : ConfirmListRow
{
    [Signal]
    public delegate void ForgetPressedEventHandler();

    [Export] public Label LastLoginLabel { get; set; } = null!;

    [Export] public Button ForgetButton { get; set; } = null!;

    private Localizer _localizer = null!;

    public AccountEntry Account { get; private set; } = null!;

    public void Setup(AccountEntry account, ButtonGroup group, DateTime now, Localizer localizer)
    {
        Account = account;
        _localizer = localizer;

        Row.ButtonGroup = group;

        TitleLabel.Text = account.Name;

        LastLoginLabel.Visible = account.LastLogin.HasValue;

        if (account.LastLogin is not { } lastLogin)
        {
            return;
        }

        var time = RelativeTime.Describe(lastLogin, now);

        localizer.Bind(LastLoginLabel, Label.PropertyName.Text, "main-menu.accounts.last-login",
            () => new Dictionary<string, object> { ["time"] = localizer.Text(time) });
    }

    public override void _Ready()
    {
        base._Ready();

        ForgetButton.Pressed += () => EmitSignal(SignalName.ForgetPressed);

        Row.FocusNeighborRight = Row.GetPathTo(ForgetButton);
        ForgetButton.FocusNeighborLeft = ForgetButton.GetPathTo(Row);
    }

    public void AskToForget()
    {
        Ask(_localizer.Text("main-menu.accounts.forget-question",
            new Dictionary<string, object> { ["name"] = Account.Name }));
    }
}
