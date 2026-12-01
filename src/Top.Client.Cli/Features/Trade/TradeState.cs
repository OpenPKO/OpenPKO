using System;
using Top.Client.Cli.Core;
using Top.Client.Messages.Account.Events;
using Top.Client.Messages.Events;
using Top.Client.Messages.Trade.Commands;
using Top.Client.Messages.Trade.Events;

namespace Top.Client.Cli.Features.Trade;

public class TradeState
{
    private TradeStartedEvent? _trade;

    public TradeState(ScenarioSession session)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        session.Subscribe<LoginSucceededEvent>(_ => _trade = null);
        session.Subscribe<DisconnectedEvent>(_ => _trade = null);
        session.Subscribe<TradeStartedEvent>(started => _trade = started);
        session.Subscribe<TradeCancelledEvent>(_ => _trade = null);
    }

    public CancelTradeCommand Cancel(uint ownId)
    {
        var trade = _trade ?? throw new StepFailedException("no trade is open");

        _trade = null;

        return new CancelTradeCommand(trade.Kind,
            ownId == trade.AcceptorId ? trade.RequesterId : trade.AcceptorId);
    }
}
