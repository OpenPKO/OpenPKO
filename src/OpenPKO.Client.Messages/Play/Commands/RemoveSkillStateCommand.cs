namespace OpenPKO.Client.Messages.Play.Commands
{
    public class RemoveSkillStateCommand : IServerCommand
    {
        public RemoveSkillStateCommand(uint worldId, int stateId)
        {
            WorldId = worldId;
            StateId = stateId;
        }

        public uint WorldId { get; }

        public int StateId { get; }
    }
}
