using System;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Combat;

public partial class PlayerMenu : PanelContainer
{
    private BlockList _blockList = null!;

    private MenuTarget? _target;

    [Signal] public delegate void FightRequestedEventHandler(FightKind kind, uint targetId, int targetHandle);

    [Signal] public delegate void PartyInviteRequestedEventHandler(string targetName);

    [Signal] public delegate void PartyLeaveRequestedEventHandler();

    [Signal] public delegate void PartyKickRequestedEventHandler(uint memberId);

    [Signal] public delegate void PrivateMessageRequestedEventHandler(string targetName);

    [Signal] public delegate void TradeRequestedEventHandler(uint targetId);

    [Signal] public delegate void StallViewRequestedEventHandler(uint sellerId);

    [Signal] public delegate void FollowRequestedEventHandler(uint targetId);

    [Export] public Label TargetNameLabel { get; set; } = null!;

    [Export] public Button DuelButton { get; set; } = null!;

    [Export] public Button PartyFightButton { get; set; } = null!;

    [Export] public Button PartyInviteButton { get; set; } = null!;

    [Export] public Button LeavePartyButton { get; set; } = null!;

    [Export] public Button KickButton { get; set; } = null!;

    [Export] public Button PrivateMessageButton { get; set; } = null!;

    [Export] public Button FollowButton { get; set; } = null!;

    [Export] public Button TradeButton { get; set; } = null!;

    [Export] public Button ViewStallButton { get; set; } = null!;

    [Export] public Button BlockButton { get; set; } = null!;

    [Export] public Button UnblockButton { get; set; } = null!;

    public uint? TargetId => (_target as CharacterMenuTarget)?.WorldId;

    public void Setup(BlockList blockList)
    {
        _blockList = blockList;
    }

    public override void _Ready()
    {
        PartyInviteButton.Pressed += () => RunEntry(target =>
            EmitSignal(SignalName.PartyInviteRequested, target.Name));
        LeavePartyButton.Pressed += () => RunEntry(_ => EmitSignal(SignalName.PartyLeaveRequested));
        PrivateMessageButton.Pressed += () => RunEntry(target =>
            EmitSignal(SignalName.PrivateMessageRequested, target.Name));
        FollowButton.Pressed += () => RunCharacterEntry(target =>
        {
            if (target.FollowTargetId is { } followTargetId)
            {
                EmitSignal(SignalName.FollowRequested, followTargetId);
            }
        });
        TradeButton.Pressed += () => RunCharacterEntry(target =>
            EmitSignal(SignalName.TradeRequested, target.WorldId));
        ViewStallButton.Pressed += () => RunCharacterEntry(target =>
            EmitSignal(SignalName.StallViewRequested, target.WorldId));
        KickButton.Pressed += () => RunCharacterEntry(target =>
            EmitSignal(SignalName.PartyKickRequested, target.WorldId));
        DuelButton.Pressed += () => RunCharacterEntry(target =>
            EmitSignal(SignalName.FightRequested, Variant.From(FightKind.Duel), target.WorldId, target.Handle));
        PartyFightButton.Pressed += () => RunCharacterEntry(target =>
            EmitSignal(SignalName.FightRequested, Variant.From(FightKind.PartyFight), target.WorldId,
                target.Handle));
        BlockButton.Pressed += () => RunEntry(target => _blockList.Block(target.Name));
        UnblockButton.Pressed += () => RunEntry(target => _blockList.Unblock(target.Name));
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
        else if (received.IsActionPressed(InputActionName.Cancel) && !GetViewport().HasTextFieldFocus())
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

    public void Open(CharacterState player, CharacterState target, bool canParty, bool canTrade,
        bool isPlayerSelling, bool isTargetSelling, uint? followTargetId, Vector2 position)
    {
        var isOther = target.WorldId != player.WorldId;
        var isInParty = player.TeamLeaderId != 0;
        var isPlayerLeader = player.IsTeamLeader;

        PartyInviteButton.Visible = canParty && isOther
                                             && (!isInParty
                                                 || (isPlayerLeader && target.TeamLeaderId != player.TeamLeaderId));
        LeavePartyButton.Visible = canParty && isInParty && target.TeamLeaderId == player.TeamLeaderId;
        PrivateMessageButton.Visible = isOther;
        FollowButton.Visible = followTargetId != null;
        TradeButton.Visible = canTrade && isOther && target.ControlType == CharacterControlType.Player;
        ViewStallButton.Visible = isOther && isTargetSelling && !isPlayerSelling;
        KickButton.Visible = false;
        DuelButton.Visible = canParty && isOther && target.ControlType == CharacterControlType.Player;
        PartyFightButton.Visible = canParty && isOther && isPlayerLeader && target.IsTeamLeader && !isPlayerSelling
                                   && !isTargetSelling;
        ShowBlockEntry(target.PlayerName, isOther);

        OpenEntries(new CharacterMenuTarget(target.PlayerName, target.WorldId, target.Handle, followTargetId),
            position);
    }

    public void OpenMember(PartyMember member, bool isPlayerLeader, bool canParty, uint? followTargetId,
        Vector2 position)
    {
        PartyInviteButton.Visible = false;
        LeavePartyButton.Visible = false;
        PrivateMessageButton.Visible = true;
        FollowButton.Visible = followTargetId != null;
        TradeButton.Visible = false;
        ViewStallButton.Visible = false;
        KickButton.Visible = canParty && isPlayerLeader;
        DuelButton.Visible = false;
        PartyFightButton.Visible = false;
        ShowBlockEntry(member.Name, true);

        OpenEntries(new CharacterMenuTarget(member.Name, member.CharacterId, 0, followTargetId), position);
    }

    public void OpenName(string targetName, PartyManager party, bool canParty, Vector2 position)
    {
        PartyInviteButton.Visible = canParty
                                    && (party.Members.Count == 0
                                        || (party.IsPlayerLeader
                                            && party.Members.All(member => member.Name != targetName)));
        LeavePartyButton.Visible = false;
        PrivateMessageButton.Visible = true;
        FollowButton.Visible = false;
        TradeButton.Visible = false;
        ViewStallButton.Visible = false;
        KickButton.Visible = false;
        DuelButton.Visible = false;
        PartyFightButton.Visible = false;
        ShowBlockEntry(targetName, true);

        OpenEntries(new MenuTarget(targetName), position);
    }

    public void Close()
    {
        _target = null;

        Hide();
    }

    private void OpenEntries(MenuTarget target, Vector2 position)
    {
        Button[] entries =
        [
            TradeButton, PartyInviteButton, LeavePartyButton, PrivateMessageButton, KickButton, ViewStallButton,
            DuelButton, PartyFightButton, BlockButton, UnblockButton, FollowButton
        ];

        if (!entries.Any(entry => entry.Visible))
        {
            Close();

            return;
        }

        _target = target;

        TargetNameLabel.Text = target.Name;

        ResetSize();
        GlobalPosition = position.Clamp(Vector2.Zero, GetViewportRect().Size - Size);

        Show();
    }

    private void ShowBlockEntry(string targetName, bool isOther)
    {
        var isBlocked = _blockList.Contains(targetName);

        BlockButton.Visible = isOther && !isBlocked;
        UnblockButton.Visible = isOther && isBlocked;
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

    private void RunCharacterEntry(Action<CharacterMenuTarget> action)
    {
        RunEntry(target =>
        {
            if (target is CharacterMenuTarget characterTarget)
            {
                action(characterTarget);
            }
        });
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

        if (GetViewport().FindHoveredBlockingControl() == null)
        {
            GetViewport().SetInputAsHandled();
        }

        return true;
    }

    private record MenuTarget(string Name);

    private record CharacterMenuTarget(string Name, uint WorldId, int Handle, uint? FollowTargetId)
        : MenuTarget(Name);
}
