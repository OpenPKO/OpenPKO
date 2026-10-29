using System;
using System.Collections.Generic;
using System.Numerics;

namespace Top.Client.Messages.Play.Commands
{
    public class CastSkillCommand : IServerCommand
    {
        public const int MaximumPathPoints = 32;

        public CastSkillCommand(uint worldId, IReadOnlyList<Vector2> path, int skillId, uint targetId,
            int targetHandle)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Count < 2 || path.Count > MaximumPathPoints)
            {
                throw new ArgumentException(
                    $"A path runs from the character's position to the target in 2 to {MaximumPathPoints} points.",
                    nameof(path));
            }

            WorldId = worldId;
            Path = path;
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
