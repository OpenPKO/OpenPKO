using System;
using Top.Client.Features.Party;
using Top.Client.Messages.Trade.Commands;
using Top.Client.Messages.Trade.Data;
using Top.Client.Messages.Trade.Events;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Trade;

public class TradeSession(InviteQueue invites)
{
    private bool _isCancelSent;

    private TradeKind _kind;

    private uint _requesterId;

    private uint _acceptorId;

    public bool IsOpen { get; private set; }

    public bool CanCancel => IsOpen && !_isCancelSent;

    public bool Request(TradeRequestedEvent requested, string requesterName, DateTime receivedAt)
    {
        if (requested.Kind != TradeKind.Character)
        {
            return false;
        }

        invites.AddInvite(InviteKind.Trade, requested.RequesterId, requesterName, receivedAt);

        return true;
    }

    public AcceptTradeCommand Accept(uint requesterId)
    {
        invites.RemoveInvite(InviteKind.Trade, requesterId);

        return new AcceptTradeCommand(TradeKind.Character, requesterId);
    }

    public void Decline(uint requesterId)
    {
        invites.RemoveInvite(InviteKind.Trade, requesterId);
    }

    public bool RemoveExpiredRequests(DateTime now)
    {
        return invites.RemoveExpiredInvites(InviteKind.Trade, now);
    }

    public void Open(TradeStartedEvent started)
    {
        _kind = started.Kind;
        _requesterId = started.RequesterId;
        _acceptorId = started.AcceptorId;
        IsOpen = true;
        _isCancelSent = false;

        invites.RemoveInvites(InviteKind.Trade);
    }

    public CancelTradeCommand? Cancel(uint ownId)
    {
        if (!CanCancel)
        {
            return null;
        }

        _isCancelSent = true;

        return new CancelTradeCommand(_kind, ownId == _acceptorId ? _requesterId : _acceptorId);
    }

    public LocalizedText Close(TradeCancelledEvent cancelled, uint ownId)
    {
        IsOpen = false;
        _isCancelSent = false;

        return new LocalizedText(cancelled.CancellerId == ownId ? "trade.cancelled.self" : "trade.cancelled.partner");
    }

    public void Leave()
    {
        IsOpen = false;
        _isCancelSent = false;

        invites.RemoveInvites(InviteKind.Trade);
    }
}
