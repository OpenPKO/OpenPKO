using System.Collections.Generic;

namespace Top.Client.Messages.Play.Data
{
    public record HitResult(bool IsDead, ChangedAttributes Attributes,
        IReadOnlyList<CharacterSkillState>? SkillStates = null);
}
