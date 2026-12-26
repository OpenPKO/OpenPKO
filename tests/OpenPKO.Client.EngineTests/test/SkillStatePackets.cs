using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.EngineTests.Test;

public static class SkillStatePackets
{
    public static void PublishStateList(this FakeServerConnection connection, uint worldId,
        params CharacterSkillState[] states)
    {
        connection.Publish(new SkillStatesChangedEvent(worldId, states));
    }

    public static void PublishHitWithStates(this FakeServerConnection connection, uint targetId, uint attackerId,
        int skillId, int fightId, IReadOnlyList<CharacterSkillState> states, int? hp = null)
    {
        connection.Publish(new CharacterHitEvent(targetId, attackerId, skillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = hp }, states), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = fightId });
    }
}
