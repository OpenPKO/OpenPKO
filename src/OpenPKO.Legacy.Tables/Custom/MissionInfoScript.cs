using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpenPKO.Legacy.Text;

namespace OpenPKO.Legacy.Tables.Custom
{
    public record MissionInfo(int Id, string Name, int Kind);

    /// <summary>
    /// Reads the quest names of scripts/lua/mission/missioninfo.lua, one
    /// <c>AddMisData(id, "name", kind)</c> call per line. The client gets the
    /// name and the log group of a quest from it, because the quest log packet
    /// carries only the quest id. Arguments after the kind and a comment after
    /// the call are ignored. A later call with the same id replaces the earlier
    /// one, as the Lua table does.
    /// </summary>
    public class MissionInfoScript
    {
        private static readonly Regex AddMissionCall = new Regex(
            @"^\s*AddMisData\s*\(\s*(?<id>\d+)\s*,\s*""(?<name>[^""]*)""\s*,\s*(?<kind>\d+)");

        private MissionInfoScript(IReadOnlyList<MissionInfo> missions)
        {
            Missions = missions;
        }

        public IReadOnlyList<MissionInfo> Missions { get; }

        public static MissionInfoScript Read(Stream stream)
        {
            var missions = new Dictionary<int, MissionInfo>();

            foreach (var line in Gbk.ReadLines(stream))
            {
                var call = AddMissionCall.Match(line);

                if (!call.Success)
                {
                    continue;
                }

                var id = int.Parse(call.Groups["id"].Value, CultureInfo.InvariantCulture);

                missions[id] = new MissionInfo(id, call.Groups["name"].Value,
                    int.Parse(call.Groups["kind"].Value, CultureInfo.InvariantCulture));
            }

            return new MissionInfoScript(missions.Values.ToList());
        }
    }
}
