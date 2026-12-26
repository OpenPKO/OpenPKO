using System;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Commands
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
