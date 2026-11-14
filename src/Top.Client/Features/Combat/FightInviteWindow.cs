using System;
using System.Collections.Generic;
using Godot;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Client.UI;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Combat;

public partial class FightInviteWindow : WindowFrame
{
    private const int InviteSeconds = 30;

    private Localizer _localizer = null!;

    private double _secondsLeft;

    private int _seconds = InviteSeconds;

    private bool _isInviter;

    [Signal] public delegate void AnsweredEventHandler(bool isAccepted);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public FightInviteTimer Timer { get; set; } = null!;

    [Export] public Label SecondsLabel { get; set; } = null!;

    [Export] public Container InviterRows { get; set; } = null!;

    [Export] public Container TargetRows { get; set; } = null!;

    [Export] public Button DeclineButton { get; set; } = null!;

    [Export] public Button AcceptButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Decline;
        DeclineButton.Pressed += Decline;
        CancelButton.Pressed += Decline;
        AcceptButton.Pressed += () => Answer(true);

        VisibilityChanged += () => SetProcess(Visible);

        SetProcess(Visible);
    }

    public override void _Process(double delta)
    {
        _secondsLeft = Math.Max(0, _secondsLeft - delta);

        UpdateTimer();

        if (_secondsLeft > 0)
        {
            return;
        }

        if (_isInviter)
        {
            Close();
        }
        else
        {
            Decline();
        }
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        localizer.Bind(SecondsLabel, Label.PropertyName.Text, "party.invite.seconds",
            () => new Dictionary<string, object> { ["seconds"] = _seconds });
    }

    public void Open(FightInvitedEvent invite, FightKind kind, bool isInviter, string mainCharacterName)
    {
        var isDuel = kind == FightKind.Duel;

        _isInviter = isInviter;
        _secondsLeft = InviteSeconds;

        Title = _localizer.Text(isDuel ? "fight-invite.duel" : "fight-invite.party-fight");
        UpdateTimer();
        ShowMembers(InviterRows, invite.InviterSide, mainCharacterName, isDuel);
        ShowMembers(TargetRows, invite.TargetSide, mainCharacterName, isDuel);

        DeclineButton.Visible = !isInviter;
        AcceptButton.Visible = !isInviter;
        CancelButton.Visible = isInviter;

        // TODO: play the open sound of the fight invite, once the client plays sounds.
        Show();
    }

    public void Decline()
    {
        Answer(false);
    }

    public void Close()
    {
        Hide();
    }

    private void Answer(bool isAccepted)
    {
        Close();
        EmitSignal(SignalName.Answered, isAccepted);
    }

    private void UpdateTimer()
    {
        var seconds = (int)Math.Ceiling(_secondsLeft);

        if (seconds != _seconds)
        {
            _seconds = seconds;

            _localizer.Refresh(SecondsLabel);
        }

        Timer.SetTimeLeft((float)(_secondsLeft / InviteSeconds));
    }

    private void ShowMembers(Container rows, IReadOnlyList<FightMember> members, string mainCharacterName,
        bool isDuel)
    {
        while (rows.GetChildCount() < members.Count)
        {
            rows.AddChild(RowScene.Instantiate<FightInviteWindowRow>());
        }

        for (var index = 0; index < rows.GetChildCount(); index++)
        {
            var row = rows.GetChild<FightInviteWindowRow>(index);

            row.Visible = index < members.Count;

            if (row.Visible)
            {
                row.SetMember(members[index], members[index].Name == mainCharacterName, isDuel);
            }
        }
    }
}
