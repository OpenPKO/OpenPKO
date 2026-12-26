using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OpenPKO.Legacy.Tables.Custom;

namespace OpenPKO.Legacy.Tables.Tests
{
    public class MissionInfoScriptTests
    {
        private static MissionInfoScript Read()
        {
            using var stream = File.OpenRead(Fixtures.Path("lua/mission/missioninfo.lua"));

            return MissionInfoScript.Read(stream);
        }

        [Test]
        public void Each_mission_line_reads_as_its_id_name_and_kind()
        {
            var missions = Read().Missions;

            Assert.That(missions[0], Is.EqualTo(new MissionInfo(1, "Welcome", 1)));
            Assert.That(missions[1], Is.EqualTo(new MissionInfo(701, "Blacksmith's Greetings", 1)));
        }

        [Test]
        public void Tabs_and_spaces_around_the_arguments_and_a_comma_in_the_name_read_as_the_script_spells_them()
        {
            var missions = Read().Missions.ToDictionary(mission => mission.Id);

            Assert.That(missions[902].Name, Is.EqualTo("Use Dumpling, Sulphur and Clover"));
            Assert.That(missions[1163], Is.EqualTo(new MissionInfo(1163, "Gemini Battle Hero", 1)));
            Assert.That(missions[7000], Is.EqualTo(new MissionInfo(7000, "Daily Mission", 1)));
        }

        [Test]
        public void Arguments_after_the_kind_and_a_comment_after_the_line_are_ignored()
        {
            var missions = Read().Missions.ToDictionary(mission => mission.Id);

            Assert.That(missions[1266], Is.EqualTo(new MissionInfo(1266, "Revival I", 1)));
            Assert.That(missions[1976], Is.EqualTo(new MissionInfo(1976, "Help Wynne", 1)));
        }

        [Test]
        public void A_commented_out_line_and_an_empty_line_read_as_no_mission()
        {
            Assert.That(Read().Missions.Select(mission => mission.Id), Has.No.Member(702));
        }

        [Test]
        public void A_later_line_with_the_same_id_replaces_the_earlier_line_in_its_place()
        {
            var missions = Read().Missions;

            Assert.That(missions.Count(mission => mission.Id == 254), Is.EqualTo(1));
            Assert.That(missions[2], Is.EqualTo(new MissionInfo(254, "Sea Haven Again", 2)));
        }

        [Test]
        public void Lines_that_end_with_a_carriage_return_read_the_same()
        {
            using var stream = new MemoryStream(Encoding.ASCII.GetBytes("AddMisData(3000\t,\t\"Guild Order\"\t,3)\r\n"));

            Assert.That(MissionInfoScript.Read(stream).Missions.Single(),
                Is.EqualTo(new MissionInfo(3000, "Guild Order", 3)));
        }
    }
}
