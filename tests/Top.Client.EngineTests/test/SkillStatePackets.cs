using System.Collections.Generic;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;

namespace Top.Client.EngineTests.Test;

public static class SkillStatePackets
{
    public static void PublishStateList(this FakeServerConnection connection, uint worldId,
        params CharacterSkillState[] states)
    {
        connection.Publish(new SkillStatesChangedEvent(worldId, states));
    }

    public static void PublishHitWithStates(this FakeServerConnection connection, uint targetId, uint attackerId,
        int skillId, int fightId, IReadOnlyList<CharacterSkillState> states, int? health = null)
    {
        connection.Publish(new CharacterHitEvent(targetId, attackerId, skillId,
            new HitResult(IsDead: false, new ChangedAttributes { Health = health }, states), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = fightId });
    }
}
