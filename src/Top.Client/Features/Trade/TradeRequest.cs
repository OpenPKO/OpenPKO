using System;
using System.Numerics;
using Top.Client.Messages.Trade.Commands;
using Top.Client.Messages.Trade.Data;

namespace Top.Client.Features.Trade;

public class TradeRequest
{
    private const float RequestRange = 8f;

    private const float WalkStopDistance = 6f;

    private uint? _targetId;

    public TradeRequestStep Start(uint targetId, Vector2 playerPosition, Vector2 targetPosition)
    {
        if (IsInRange(playerPosition, targetPosition))
        {
            _targetId = null;

            return RequestTrade(targetId);
        }

        _targetId = targetId;

        return new TradeRequestStep(WalkTarget: targetPosition
                                                + (Vector2.Normalize(playerPosition - targetPosition)
                                                   * WalkStopDistance));
    }

    public void Cancel()
    {
        _targetId = null;
    }

    public TradeRequestStep Update(Vector2 playerPosition, bool isPlayerMoving,
        Func<uint, Vector2?> findTargetPosition)
    {
        if (findTargetPosition == null)
        {
            throw new ArgumentNullException(nameof(findTargetPosition));
        }

        if (_targetId is not { } targetId)
        {
            return TradeRequestStep.None;
        }

        if (findTargetPosition(targetId) is not { } targetPosition)
        {
            _targetId = null;

            return TradeRequestStep.None;
        }

        if (!IsInRange(playerPosition, targetPosition))
        {
            if (!isPlayerMoving)
            {
                _targetId = null;
            }

            return TradeRequestStep.None;
        }

        _targetId = null;

        return RequestTrade(targetId);
    }

    private static bool IsInRange(Vector2 playerPosition, Vector2 targetPosition)
    {
        return Vector2.Distance(playerPosition, targetPosition) <= RequestRange;
    }

    private static TradeRequestStep RequestTrade(uint targetId)
    {
        return new TradeRequestStep(new RequestTradeCommand(TradeKind.Character, targetId));
    }
}
