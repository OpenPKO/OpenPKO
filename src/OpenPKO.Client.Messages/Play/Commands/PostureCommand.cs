using System;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class PostureCommand : IServerCommand
    {
        public PostureCommand(uint worldId, CharacterPosture posture)
        {
            WorldId = worldId;
            Posture = posture ?? throw new ArgumentNullException(nameof(posture));
        }

        public uint WorldId { get; }

        public CharacterPosture Posture { get; }
    }
}
