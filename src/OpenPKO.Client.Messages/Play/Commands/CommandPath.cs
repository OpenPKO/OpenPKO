using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public static class CommandPath
    {
        private const int MaximumPointCount = 32;

        public static IReadOnlyList<Vector2> Require(IReadOnlyList<Vector2> path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Count < 2 || path.Count > MaximumPointCount)
            {
                throw new ArgumentException(
                    $"A path runs from the character's position to the target in 2 to {MaximumPointCount} points.",
                    nameof(path));
            }

            return path;
        }
    }
}
