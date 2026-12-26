namespace OpenPKO.Client.Messages.Play.Commands
{
    public class UpgradeSkillCommand : IServerCommand
    {
        public UpgradeSkillCommand(int skillId)
        {
            SkillId = skillId;
        }

        public int SkillId { get; }
    }
}
