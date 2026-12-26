using System;

namespace OpenPKO.Client.Messages.Play.Data
{
    public record CharacterSkillState(int Id, int Level, TimeSpan? TimeLeft = null, TimeSpan? Duration = null);
}
