using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Features.SkillStates;

public record QueuedStateList(
    uint WorldId,
    IReadOnlyList<CharacterSkillState> States,
    SkillStateListType Type,
    IReadOnlyList<CharacterHitEvent> HitsAhead);
