using System.Collections.Generic;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;

namespace Top.Client.Features.SkillStates;

public record QueuedStateList(
    uint WorldId,
    IReadOnlyList<CharacterSkillState> States,
    SkillStateListType Type,
    IReadOnlyList<CharacterHitEvent> HitsAhead);
