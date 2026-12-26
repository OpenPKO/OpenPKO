using System.Numerics;
using OpenPKO.Client.Messages.Trade.Commands;

namespace OpenPKO.Client.Features.Trade;

public record TradeRequestStep(RequestTradeCommand? Request = null, Vector2? WalkTarget = null)
{
    public static readonly TradeRequestStep None = new();
}
