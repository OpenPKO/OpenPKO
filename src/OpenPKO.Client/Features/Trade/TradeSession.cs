using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Trade;

public class TradeSession(InviteQueue invites)
{
    public const int SlotCount = 18;

    private bool _isCancelSent;

    private TradeKind _kind;

    private uint _requesterId;

    private uint _acceptorId;

    private uint _ownId;

    public bool IsOpen { get; private set; }

    public bool CanCancel => IsOpen && !_isCancelSent;

    public TradeSide Own { get; } = new();

    public TradeSide Partner { get; } = new();

    public uint PartnerId => _ownId == _acceptorId ? _requesterId : _acceptorId;

    public bool IsPartnerShown => Partner.IsLocked;

    public bool CanChangeOwnSide => CanCancel && !Own.IsLocked;

    public bool CanLock => CanChangeOwnSide;

    public bool CanConfirm => CanCancel && Own.IsLocked && Partner.IsLocked && !Own.IsConfirmed;

    public IReadOnlyCollection<int> UsedBagSlots =>
        Own.Items.OfType<TradeItem>().Select(item => item.BagSlot).ToHashSet();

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

    public void Open(TradeStartedEvent started, uint ownId)
    {
        _kind = started.Kind;
        _requesterId = started.RequesterId;
        _acceptorId = started.AcceptorId;
        _ownId = ownId;

        Reset();
        IsOpen = true;

        invites.RemoveInvites(InviteKind.Trade);
    }

    public PutTradeItemCommand? Put(int tradeSlot, int bagSlot, int count)
    {
        return CanPut(tradeSlot, bagSlot) && count > 0
            ? new PutTradeItemCommand(_kind, PartnerId, tradeSlot, bagSlot, count)
            : null;
    }

    public bool CanPut(int tradeSlot, int bagSlot)
    {
        return CanChangeOwnSide && TradeSide.IsSlot(tradeSlot) && Own.Items[tradeSlot] == null
               && !UsedBagSlots.Contains(bagSlot);
    }

    public TakeTradeItemCommand? Take(int tradeSlot)
    {
        return CanChangeOwnSide && TradeSide.IsSlot(tradeSlot) && Own.Items[tradeSlot] is { } item
            ? new TakeTradeItemCommand(_kind, PartnerId, tradeSlot, item.BagSlot)
            : null;
    }

    public SetTradeGoldCommand? SetGold(long gold)
    {
        return CanChangeOwnSide && gold >= 0 ? new SetTradeGoldCommand(_kind, PartnerId, gold) : null;
    }

    public LockTradeCommand? Lock()
    {
        if (!CanLock)
        {
            return null;
        }

        Own.Lock();

        return new LockTradeCommand(_kind, PartnerId);
    }

    public ConfirmTradeCommand? Confirm()
    {
        if (!CanConfirm)
        {
            return null;
        }

        Own.Confirm();

        return new ConfirmTradeCommand(_kind, PartnerId);
    }

    public bool AddItem(TradeItemAddedEvent added)
    {
        return TradeSide.IsSlot(added.TradeSlot) && ChangeSide(added.CharacterId,
            side => side.SetItem(added.TradeSlot, new TradeItem(added.BagSlot, added.Item)));
    }

    public bool RemoveItem(TradeItemRemovedEvent removed)
    {
        return TradeSide.IsSlot(removed.TradeSlot)
               && ChangeSide(removed.CharacterId, side => side.SetItem(removed.TradeSlot, null));
    }

    public bool ChangeGold(TradeGoldChangedEvent changed)
    {
        return ChangeSide(changed.CharacterId, side => side.SetGold(changed.Gold));
    }

    public bool ReceiveLock(TradeLockedEvent locked)
    {
        return ChangeSide(locked.CharacterId, side => side.Lock());
    }

    public bool ReceiveConfirm(TradeConfirmedEvent confirmed)
    {
        return ChangeSide(confirmed.CharacterId, side => side.Confirm());
    }

    public CancelTradeCommand? Cancel()
    {
        if (!CanCancel)
        {
            return null;
        }

        _isCancelSent = true;

        return new CancelTradeCommand(_kind, PartnerId);
    }

    public TradeOutcome Finish(TradeFinishedEvent finished, int freeBagSlots)
    {
        var bagWarning = finished.IsSuccessful && freeBagSlots < Partner.ItemCount
            ? new LocalizedText("trade.result.bag-slots")
            : null;

        IsOpen = false;
        Reset();

        return new TradeOutcome(bagWarning,
            new LocalizedText(finished.IsSuccessful ? "trade.result.success" : "trade.result.failure"));
    }

    public LocalizedText Close(TradeCancelledEvent cancelled, uint ownId)
    {
        IsOpen = false;
        Reset();

        return new LocalizedText(cancelled.CancellerId == ownId ? "trade.cancelled.self" : "trade.cancelled.partner");
    }

    public void Leave()
    {
        IsOpen = false;
        Reset();

        invites.RemoveInvites(InviteKind.Trade);
    }

    private void Reset()
    {
        _isCancelSent = false;
        Own.Clear();
        Partner.Clear();
    }

    private bool ChangeSide(uint characterId, Action<TradeSide> change)
    {
        var side = !IsOpen ? null
            : characterId == _ownId ? Own
            : characterId == PartnerId ? Partner
            : null;

        if (side == null)
        {
            return false;
        }

        change(side);

        return true;
    }
}
