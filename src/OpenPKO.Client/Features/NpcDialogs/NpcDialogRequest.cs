using System;
using System.Numerics;
using OpenPKO.Client.Messages.NpcDialog.Commands;

namespace OpenPKO.Client.Features.NpcDialogs;

public class NpcDialogRequest
{
    private const float WalkStopDistance = 2f;

    private uint? _targetId;

    public NpcDialogRequestStep Start(uint npcId, Vector2 playerPosition, Vector2 npcPosition)
    {
        if (NpcDialog.IsInRange(playerPosition, npcPosition))
        {
            _targetId = null;

            return RequestDialog(npcId, npcPosition);
        }

        _targetId = npcId;

        return new NpcDialogRequestStep(WalkTarget: npcPosition
                                                    + (Vector2.Normalize(playerPosition - npcPosition)
                                                       * WalkStopDistance));
    }

    public void Cancel()
    {
        _targetId = null;
    }

    public NpcDialogRequestStep Update(Vector2 playerPosition, bool isPlayerMoving,
        Func<uint, Vector2?> findNpcPosition)
    {
        if (_targetId is not { } targetId)
        {
            return NpcDialogRequestStep.None;
        }

        if (findNpcPosition(targetId) is not { } targetPosition)
        {
            _targetId = null;

            return NpcDialogRequestStep.None;
        }

        if (!NpcDialog.IsInRange(playerPosition, targetPosition))
        {
            if (!isPlayerMoving)
            {
                _targetId = null;
            }

            return NpcDialogRequestStep.None;
        }

        _targetId = null;

        return RequestDialog(targetId, targetPosition);
    }

    private static NpcDialogRequestStep RequestDialog(uint npcId, Vector2 npcPosition)
    {
        return new NpcDialogRequestStep(new OpenNpcDialogCommand(npcId), FaceTarget: npcPosition);
    }
}
