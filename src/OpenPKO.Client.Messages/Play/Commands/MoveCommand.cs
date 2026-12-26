using System.Collections.Generic;
using System.Numerics;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class MoveCommand : IServerCommand
    {
        public MoveCommand(uint worldId, IReadOnlyList<Vector2> path)
        {
            WorldId = worldId;
            Path = CommandPath.Require(path);
        }

        public uint WorldId { get; }

        public IReadOnlyList<Vector2> Path { get; }
    }
}
