using System.Collections.Generic;
using System.Numerics;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class CastSkillCommand : IServerCommand
    {
        public CastSkillCommand(uint worldId, IReadOnlyList<Vector2> path, int skillId, uint targetId,
            int targetHandle)
        {
            WorldId = worldId;
            Path = CommandPath.Require(path);
            SkillId = skillId;
            TargetId = targetId;
            TargetHandle = targetHandle;
        }

        public uint WorldId { get; }

        public IReadOnlyList<Vector2> Path { get; }

        public int SkillId { get; }

        public uint TargetId { get; }

        public int TargetHandle { get; }
    }
}
