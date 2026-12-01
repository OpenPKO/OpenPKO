using System.Numerics;
using Top.Client.Messages.Trade.Commands;

namespace Top.Client.Features.Trade;

public record TradeRequestStep(RequestTradeCommand? Request = null, Vector2? WalkTarget = null)
{
    public static readonly TradeRequestStep None = new();
}
