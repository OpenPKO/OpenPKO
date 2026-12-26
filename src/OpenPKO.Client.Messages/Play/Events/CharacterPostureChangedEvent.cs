using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class CharacterPostureChangedEvent : IServerEvent
    {
        public CharacterPostureChangedEvent(uint worldId, CharacterPosture posture)
        {
            WorldId = worldId;
            Posture = posture;
        }

        public uint WorldId { get; }

        public CharacterPosture Posture { get; }
    }
}
