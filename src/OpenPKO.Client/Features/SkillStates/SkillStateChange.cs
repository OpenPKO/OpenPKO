using System.Collections.Generic;

namespace OpenPKO.Client.Features.SkillStates;

public record SkillStateChange(
    IReadOnlyList<SkillState> Added,
    IReadOnlyList<SkillState> Removed,
    IReadOnlyList<SkillState> Kept);
