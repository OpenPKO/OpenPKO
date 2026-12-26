using System;
using System.Collections.Generic;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Events;

namespace OpenPKO.Client.Cli.Features.Trade;

public class TradeState
{
    private readonly Dictionary<TradeSlot, int> _bagSlots = [];

    private TradeStartedEvent? _trade;

    public TradeState(ScenarioSession session)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        session.Subscribe<LoginSucceededEvent>(_ => Close());
        session.Subscribe<DisconnectedEvent>(_ => Close());
        session.Subscribe<TradeStartedEvent>(started =>
        {
            Close();
            _trade = started;
        });
        session.Subscribe<TradeCancelledEvent>(_ => Close());
        session.Subscribe<TradeFinishedEvent>(_ => Close());
        session.Subscribe<TradeItemAddedEvent>(added =>
            _bagSlots[new TradeSlot(added.CharacterId, added.TradeSlot)] = added.BagSlot);
        session.Subscribe<TradeItemRemovedEvent>(removed =>
            _bagSlots.Remove(new TradeSlot(removed.CharacterId, removed.TradeSlot)));
    }

    public CancelTradeCommand Cancel(uint ownId)
    {
        var trade = RequireTrade();

        Close();

        return new CancelTradeCommand(trade.Kind, PartnerOf(trade, ownId));
    }

    public PutTradeItemCommand Put(uint ownId, int tradeSlot, int bagSlot, int count)
    {
        var trade = RequireTrade();

        return new PutTradeItemCommand(trade.Kind, PartnerOf(trade, ownId), tradeSlot, bagSlot, count);
    }

    public TakeTradeItemCommand Take(uint ownId, int tradeSlot)
    {
        var trade = RequireTrade();

        if (!_bagSlots.TryGetValue(new TradeSlot(ownId, tradeSlot), out var bagSlot))
        {
            throw new StepFailedException($"trade slot {tradeSlot} has no own item");
        }

        return new TakeTradeItemCommand(trade.Kind, PartnerOf(trade, ownId), tradeSlot, bagSlot);
    }

    public SetTradeGoldCommand SetGold(uint ownId, long gold)
    {
        var trade = RequireTrade();

        return new SetTradeGoldCommand(trade.Kind, PartnerOf(trade, ownId), gold);
    }

    public LockTradeCommand Lock(uint ownId)
    {
        var trade = RequireTrade();

        return new LockTradeCommand(trade.Kind, PartnerOf(trade, ownId));
    }

    public ConfirmTradeCommand Confirm(uint ownId)
    {
        var trade = RequireTrade();

        return new ConfirmTradeCommand(trade.Kind, PartnerOf(trade, ownId));
    }

    private static uint PartnerOf(TradeStartedEvent trade, uint ownId)
    {
        return ownId == trade.AcceptorId ? trade.RequesterId : trade.AcceptorId;
    }

    private TradeStartedEvent RequireTrade()
    {
        return _trade ?? throw new StepFailedException("no trade is open");
    }

    private void Close()
    {
        _trade = null;
        _bagSlots.Clear();
    }

    private record TradeSlot(uint CharacterId, int Slot);
}
