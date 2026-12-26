namespace OpenPKO.Client.Messages.NpcDialog.Commands
{
    public class CompleteQuestCommand : IServerCommand
    {
        public CompleteQuestCommand(uint npcId, byte rewardIndex)
        {
            NpcId = npcId;
            RewardIndex = rewardIndex;
        }

        public uint NpcId { get; }

        public byte RewardIndex { get; }
    }
}
