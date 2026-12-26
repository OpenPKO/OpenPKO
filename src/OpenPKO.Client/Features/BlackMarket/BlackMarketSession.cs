using System.Collections.Generic;
using System.Numerics;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.BlackMarket.Commands;
using OpenPKO.Client.Messages.BlackMarket.Data;
using OpenPKO.Client.Messages.BlackMarket.Events;

namespace OpenPKO.Client.Features.BlackMarket;

public class BlackMarketSession
{
    private readonly List<BlackMarketExchange> _received = [];

    public bool IsOpen { get; private set; }

    public uint NpcId { get; private set; }

    public string NpcName { get; private set; } = string.Empty;

    public IReadOnlyList<BlackMarketExchange> Exchanges { get; private set; } = [];

    public IReadOnlyList<BlackMarketExchange> Received => _received;

    public void Open(BlackMarketOpenedEvent opened, string npcFullName)
    {
        NpcId = opened.NpcId;
        NpcName = NpcFullName.Parse(npcFullName).Name;
        Exchanges = opened.Exchanges;
        _received.Clear();
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
        _received.Clear();
    }

    public bool CloseByDistance(Vector2 playerPosition, Vector2? npcPosition)
    {
        if (!IsOpen || npcPosition is not { } position || NpcDialog.IsInRange(playerPosition, position))
        {
            return false;
        }

        Close();

        return true;
    }

    public bool Change(BlackMarketExchangesChangedEvent changed)
    {
        if (!IsOpen || changed.NpcId != NpcId)
        {
            return false;
        }

        Exchanges = changed.Exchanges;

        return true;
    }

    public BlackMarketExchange? ExchangeAt(int index)
    {
        return index >= 0 && index < Exchanges.Count ? Exchanges[index] : null;
    }

    public bool CanPay(int index, CharacterInventory inventory)
    {
        return ExchangeAt(index) is { } exchange && inventory.CountInBag(exchange.GiveItemId) >= exchange.GiveCount;
    }

    public ExchangeBlackMarketItemsCommand? Exchange(int index, CharacterInventory inventory,
        out BlackMarketFailure? failure)
    {
        failure = null;

        if (!IsOpen || ExchangeAt(index) is not { } exchange)
        {
            return null;
        }

        failure = !CanPay(index, inventory) ? BlackMarketFailure.NotEnoughItems
            : inventory.IsBagLocked ? BlackMarketFailure.BagLocked
            : !inventory.HasFreeBagSlot ? BlackMarketFailure.BagFull
            : null;

        return failure == null ? new ExchangeBlackMarketItemsCommand(NpcId, exchange, index) : null;
    }

    public bool Receive(BlackMarketExchangedEvent exchanged)
    {
        if (!IsOpen)
        {
            return false;
        }

        _received.Add(exchanged.Exchange);

        return true;
    }
}
