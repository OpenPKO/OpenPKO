using System.Collections.Generic;
using System.Numerics;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class CastSkillOnGroundCommand : IServerCommand
    {
        public CastSkillOnGroundCommand(uint worldId, IReadOnlyList<Vector2> path, int skillId, Vector2 groundPoint)
        {
            WorldId = worldId;
            Path = CommandPath.Require(path);
            SkillId = skillId;
            GroundPoint = groundPoint;
        }

        public uint WorldId { get; }

        public IReadOnlyList<Vector2> Path { get; }

        public int SkillId { get; }

        public Vector2 GroundPoint { get; }
    }
}
