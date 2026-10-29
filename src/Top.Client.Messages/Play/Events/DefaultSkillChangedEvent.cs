namespace Top.Client.Messages.Play.Events
{
    public class DefaultSkillChangedEvent : IServerEvent
    {
        public DefaultSkillChangedEvent(uint worldId, int skillId)
        {
            WorldId = worldId;
            SkillId = skillId;
        }

        public uint WorldId { get; }

        public int SkillId { get; }
    }
}
