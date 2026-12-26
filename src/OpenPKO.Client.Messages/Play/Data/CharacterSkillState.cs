using System;

namespace Top.Client.Messages.Play.Data
{
    public record CharacterSkillState(int Id, int Level, TimeSpan? TimeLeft = null, TimeSpan? Duration = null);
}
