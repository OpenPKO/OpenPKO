using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Party;

public partial class InviteCard : Control
{
    private InviteKind _kind;

    private uint _inviterId;

    private DateTime _receivedAt;

    private Localizer _localizer = null!;

    private int _seconds = InviteQueue.InviteSeconds;

    [Signal] public delegate void AcceptedEventHandler(InviteKind kind, uint inviterId);

    [Signal] public delegate void DeclinedEventHandler(InviteKind kind, uint inviterId);

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label SecondsLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label TextLabel { get; set; } = null!;

    [Export] public Control MeterFill { get; set; } = null!;

    [Export] public Button DeclineButton { get; set; } = null!;

    [Export] public Button AcceptButton { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        localizer.Bind(SecondsLabel, Label.PropertyName.Text, "party.invite.seconds",
            () => new Dictionary<string, object> { ["seconds"] = _seconds });
    }

    public override void _Ready()
    {
        DeclineButton.Pressed += () => EmitSignal(SignalName.Declined, Variant.From(_kind), _inviterId);
        AcceptButton.Pressed += () => EmitSignal(SignalName.Accepted, Variant.From(_kind), _inviterId);

        VisibilityChanged += () => SetProcess(Visible);

        SetProcess(Visible);
    }

    public override void _Process(double delta)
    {
        UpdateTimer();
    }

    public void SetInvite(PendingInvite invite)
    {
        _kind = invite.Kind;
        _inviterId = invite.InviterId;
        _receivedAt = invite.ReceivedAt;
        NameLabel.Text = invite.Name;

        var keyPrefix = invite.Kind == InviteKind.Trade ? "trade.request" : "party.invite";

        _localizer.Bind(TitleLabel, Label.PropertyName.Text, $"{keyPrefix}.title");
        _localizer.Bind(TextLabel, Label.PropertyName.Text, $"{keyPrefix}.text");

        UpdateTimer();
    }

    private void UpdateTimer()
    {
        var remaining = InviteQueue.InviteSeconds - (DateTime.UtcNow - _receivedAt).TotalSeconds;
        var fraction = Mathf.Clamp((float)(remaining / InviteQueue.InviteSeconds), 0f, 1f);

        var seconds = Math.Clamp((int)Math.Ceiling(remaining), 0, InviteQueue.InviteSeconds);

        if (seconds != _seconds)
        {
            _seconds = seconds;

            _localizer.Refresh(SecondsLabel);
        }

        MeterFill.AnchorRight = fraction;
    }
}
