using System.Collections.Generic;

namespace Top.Client.Features.SkillStates;

public record SkillStateChange(
    IReadOnlyList<SkillState> Added,
    IReadOnlyList<SkillState> Removed,
    IReadOnlyList<SkillState> Kept);
