using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Legacy.Tables.Tests
{
    public class CharacterInfoTableTests
    {
        private static Table<CharacterInfoRecord> ReadFixture()
        {
            using var stream = File.OpenRead(Fixtures.Path("tables/characterinfo.txt"));
            return TableFile.Read<CharacterInfoRecord>(stream);
        }

        [Test]
        public void Reads_known_row_values()
        {
            var table = ReadFixture();
            var record = table[1];

            Assert.That(record.Name, Is.EqualTo("Long Haired Guy"));
            Assert.That(record.ModalType, Is.EqualTo(CharacterModalType.MainCharacter));
            Assert.That(record.ControlType, Is.EqualTo(CharacterControlType.Player));
            Assert.That(record.Model, Is.EqualTo(0));
            Assert.That(record.ActionId, Is.EqualTo(1));
            Assert.That(record.Parts, Is.EqualTo(new[] { 2000, 255, 464, 640, 816, 0, 0, 0 }));
            Assert.That(record.EquipItemTypes, Is.EqualTo(new[] { 1, 2, 3, 4, 7, 8 }));
            Assert.That(record.Height, Is.EqualTo(2.599f).Within(1e-5f));
            Assert.That(record.MoveSpeed, Is.EqualTo(480));
            Assert.That(record.Scaling, Is.EqualTo(new Vector3(1f, 1f, 1f)));
        }

        [Test]
        public void Reads_the_ai_values_of_the_server_ai_script()
        {
            var table = ReadFixture();

            Assert.That(table[1].Ai, Is.EqualTo(CharacterAiType.AttackPassive));
            Assert.That(table[31].Ai, Is.EqualTo(CharacterAiType.AttackReactive));
            Assert.That(table[35].Ai, Is.EqualTo(CharacterAiType.AttackActive));
        }

        [Test]
        public void A_row_that_ends_at_the_scaling_column_reads_its_boss_ai_and_its_scaling()
        {
            var columns = File.ReadLines(Fixtures.Path("tables/characterinfo.txt"))
                .First(line => line.StartsWith("1\t"))
                .Split('\t');

            columns[53] = "30";
            columns[^2] = "2.0,1.5,1.0";

            using var stream = new MemoryStream(Encoding.ASCII.GetBytes(string.Join("\t", columns[..^1])));
            var record = TableFile.Read<CharacterInfoRecord>(stream)[1];

            Assert.That(record.Ai, Is.EqualTo(CharacterAiType.Kara));
            Assert.That(record.Scaling, Is.EqualTo(new Vector3(2f, 1.5f, 1f)));
        }

        [Test]
        public void Framework_maps_to_action_id_for_the_rig_converter()
        {
            var table = ReadFixture();

            CharacterInfoRecord match = table.FirstOrDefault(record => record.Model == 1);

            Assert.That(match, Is.Not.Null);
            Assert.That(match.ActionId, Is.EqualTo(2));
        }
    }
}
