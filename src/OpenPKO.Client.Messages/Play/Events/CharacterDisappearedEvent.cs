using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class CharacterDisappearedEvent : IServerEvent
    {
        public CharacterDisappearedEvent(uint worldId, SeeType seeType)
        {
            WorldId = worldId;
            SeeType = seeType;
        }

        public uint WorldId { get; }

        public SeeType SeeType { get; }
    }
}
