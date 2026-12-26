using System;
using System.Linq;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// The key frames of a pose as events of its logical action, named after
    /// that action. An action the names do not cover gets <see cref="AnimationEvent.Mark"/>.
    /// A run steps only at its first key frame, as the original plays the
    /// footstep at key frame 0 alone; its other key frames are marks.
    /// </summary>
    public static class AnimationEvents
    {
        private const int SecondsDecimals = 3;

        public static AnimationEvent[] FromKeyFrames(string owner, int action, CharacterAction pose)
        {
            var events = pose.KeyFrames
                .Select((frame, index) => new KeyFrame(frame, NameFor(action, index)))
                .Where(key => IsInRange(owner, pose, key.Frame))
                .Select(key => new AnimationEvent { Name = key.Name, Time = ToSeconds(key.Frame - pose.StartFrame) })
                .ToArray();

            return events.Length > 0 ? events : null;
        }

        private static string NameFor(int action, int keyFrameIndex)
        {
            return action switch
            {
                5 or 6 when keyFrameIndex == 0 => AnimationEvent.Footstep,
                5 or 6 => AnimationEvent.Mark,
                >= 7 and <= 15 or 40 or 41 => AnimationEvent.Hit,
                28 => AnimationEvent.Mine,
                29 => AnimationEvent.Gather,
                17 => AnimationEvent.Death,
                1 or 4 => AnimationEvent.Breath,
                38 => AnimationEvent.Beat,
                _ => AnimationEvent.Mark,
            };
        }

        private static bool IsInRange(string owner, CharacterAction pose, int frame)
        {
            if (frame >= pose.StartFrame && frame <= pose.EndFrame)
            {
                return true;
            }

            Log.Warning($"{owner}: pose {pose.ActionNo} has key frame {frame} outside its range " +
                        $"{pose.StartFrame}-{pose.EndFrame}, it is left out");

            return false;
        }

        private static float ToSeconds(int frames)
        {
            return MathF.Round(frames / AnimationRate.FramesPerSecond, SecondsDecimals);
        }

        private record KeyFrame(int Frame, string Name);
    }
}
