using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Legacy.Protocol.Messages.Characters;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class SkillStateMapper
    {
        private const uint MillisecondsPerSecond = 1000;

        public static IReadOnlyList<CharacterSkillState> ToSkillStates(uint serverTime,
            IReadOnlyList<SkillState> states)
        {
            if (states == null)
            {
                throw new ArgumentNullException(nameof(states));
            }

            return states.Select(state => new CharacterSkillState(state.Id, state.Level, ToTimeLeft(serverTime, state),
                    state.Duration == 0 ? null : TimeSpan.FromSeconds(state.Duration)))
                .ToArray();
        }

        private static TimeSpan? ToTimeLeft(uint serverTime, SkillState state)
        {
            if (state.Duration == 0)
            {
                return null;
            }

            var seconds = (long)(state.StartTime / MillisecondsPerSecond) + state.Duration
                          - (serverTime / MillisecondsPerSecond);

            return TimeSpan.FromSeconds(Math.Max(seconds, 0));
        }
    }
}
