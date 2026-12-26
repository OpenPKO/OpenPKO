using System;
using System.Numerics;
using OpenPKO.Client.Messages.Stall.Commands;

namespace OpenPKO.Client.Features.Stall;

public class StallRequest
{
    private const float WalkRange = 3f;

    private const float ViewRange = 5f;

    private const float WalkStopDistance = 2.5f;

    private uint? _sellerId;

    public StallRequestStep Start(uint sellerId, Vector2 playerPosition, Vector2 sellerPosition)
    {
        if (Vector2.Distance(playerPosition, sellerPosition) <= WalkRange)
        {
            _sellerId = null;

            return RequestView(sellerId, sellerPosition);
        }

        _sellerId = sellerId;

        return new StallRequestStep(WalkTarget: sellerPosition
                                                + (Vector2.Normalize(playerPosition - sellerPosition)
                                                   * WalkStopDistance));
    }

    public void Cancel()
    {
        _sellerId = null;
    }

    public StallRequestStep Update(Vector2 playerPosition, bool isPlayerMoving, Func<uint, Vector2?> findSellerPosition)
    {
        ArgumentNullException.ThrowIfNull(findSellerPosition);

        if (_sellerId is not { } sellerId)
        {
            return StallRequestStep.None;
        }

        if (findSellerPosition(sellerId) is not { } sellerPosition)
        {
            _sellerId = null;

            return StallRequestStep.None;
        }

        if (isPlayerMoving)
        {
            return StallRequestStep.None;
        }

        _sellerId = null;

        return Vector2.Distance(playerPosition, sellerPosition) <= ViewRange
            ? RequestView(sellerId, sellerPosition)
            : StallRequestStep.None;
    }

    private static StallRequestStep RequestView(uint sellerId, Vector2 sellerPosition)
    {
        return new StallRequestStep(new ViewStallCommand(sellerId), FaceTarget: sellerPosition);
    }
}
