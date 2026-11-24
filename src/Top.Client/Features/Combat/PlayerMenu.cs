using System;
using System.Linq;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Characters;
using Top.Client.Features.Party;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Combat;

public partial class PlayerMenu : PanelContainer
{
    private MenuTarget? _target;

    [Signal] public delegate void FightRequestedEventHandler(FightKind kind, uint targetId, int targetHandle);

    [Signal] public delegate void PartyInviteRequestedEventHandler(string targetName);

    [Signal] public delegate void PartyLeaveRequestedEventHandler();

    [Signal] public delegate void PartyKickRequestedEventHandler(uint memberId);

    [Export] public Label TargetNameLabel { get; set; } = null!;

    [Export] public Button DuelButton { get; set; } = null!;

    [Export] public Button PartyFightButton { get; set; } = null!;

    [Export] public Button PartyInviteButton { get; set; } = null!;

    [Export] public Button LeavePartyButton { get; set; } = null!;

    [Export] public Button KickButton { get; set; } = null!;

    public uint? TargetId => _target?.WorldId;

    public override void _Ready()
    {
        DuelButton.Pressed += () => RunEntry(target =>
            EmitSignal(SignalName.FightRequested, Variant.From(FightKind.Duel), target.WorldId, target.Handle));
        PartyFightButton.Pressed += () => RunEntry(target =>
            EmitSignal(SignalName.FightRequested, Variant.From(FightKind.PartyFight), target.WorldId,
                target.Handle));
        PartyInviteButton.Pressed += () => RunEntry(target =>
            EmitSignal(SignalName.PartyInviteRequested, target.Name));
        LeavePartyButton.Pressed += () => RunEntry(_ => EmitSignal(SignalName.PartyLeaveRequested));
        KickButton.Pressed += () => RunEntry(target => EmitSignal(SignalName.PartyKickRequested, target.WorldId));
    }

    public override void _Input(InputEvent received)
    {
        if (!Visible)
        {
            return;
        }

        if (IsOutsideClick(received))
        {
            Close();
        }
        else if (received.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }

    // TODO: a stall of the player or of the target hides Party fight, once the client knows the stall state.
    public void Open(CharacterState player, CharacterState target, Vector2 position)
    {
        var isOther = target.WorldId != player.WorldId;
        var isInParty = player.TeamLeaderId != 0;
        var isPlayerLeader = NameplateRule.IsTeamLeader(player);

        DuelButton.Visible = isOther && target.ControlType == CharacterControlType.Player;
        PartyFightButton.Visible = isOther && isPlayerLeader && NameplateRule.IsTeamLeader(target);
        PartyInviteButton.Visible = isOther
                                    && (!isInParty
                                        || (isPlayerLeader && target.TeamLeaderId != player.TeamLeaderId));
        LeavePartyButton.Visible = isInParty && target.TeamLeaderId == player.TeamLeaderId;
        KickButton.Visible = false;

        OpenEntries(new MenuTarget(target.WorldId, target.Handle, target.Name), position);
    }

    public void OpenMember(PartyRosterMember member, bool isPlayerLeader, Vector2 position)
    {
        DuelButton.Visible = false;
        PartyFightButton.Visible = false;
        PartyInviteButton.Visible = false;
        LeavePartyButton.Visible = false;
        KickButton.Visible = isPlayerLeader;

        OpenEntries(new MenuTarget(member.CharacterId, 0, member.Name), position);
    }

    public void Close()
    {
        _target = null;

        Hide();
    }

    private void OpenEntries(MenuTarget target, Vector2 position)
    {
        Button[] entries = [DuelButton, PartyFightButton, PartyInviteButton, LeavePartyButton, KickButton];

        if (!entries.Any(entry => entry.Visible))
        {
            Close();

            return;
        }

        _target = target;

        TargetNameLabel.Text = target.Name;

        ResetSize();
        GlobalPosition = position.Clamp(Vector2.Zero, GetViewportRect().Size - Size);

        // TODO: play the open sound of the player menu, once the client plays sounds.
        Show();
    }

    private void RunEntry(Action<MenuTarget> action)
    {
        if (_target is not { } target)
        {
            return;
        }

        Close();
        action(target);
    }

    private bool IsOutsideClick(InputEvent received)
    {
        if (received is not InputEventMouseButton
            {
                Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle,
            } click || GetGlobalRect().HasPoint(click.Position))
        {
            return false;
        }

        if (GetViewport().GuiGetHoveredControl() == null)
        {
            GetViewport().SetInputAsHandled();
        }

        return true;
    }

    private record MenuTarget(uint WorldId, int Handle, string Name);
}
