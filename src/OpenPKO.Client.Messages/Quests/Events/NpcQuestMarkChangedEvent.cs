using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Quests.Events
{
    public class NpcQuestMarkChangedEvent : IServerEvent
    {
        public NpcQuestMarkChangedEvent(uint worldId, NpcQuestMark mark)
        {
            WorldId = worldId;
            Mark = mark;
        }

        public uint WorldId { get; }

        public NpcQuestMark Mark { get; }
    }
}
