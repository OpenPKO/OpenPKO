using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Contracts.Tables.Tests
{
    public class ItemEntryTests
    {
        private static readonly ItemEntry Hair = new ItemEntry
        {
            Id = 2000,
            EquipSlots = new[] { 0 },
            ModelPaths = new Dictionary<int, string>
            {
                [1] = "models/character/0000000001.glb", [3] = "models/character/0002000001.glb",
            },
        };

        [Test]
        public void A_rig_wears_the_model_of_its_own_rig()
        {
            Assert.That(Hair.ModelPathFor(1), Is.EqualTo("models/character/0000000001.glb"));
            Assert.That(Hair.ModelPathFor(3), Is.EqualTo("models/character/0002000001.glb"));
        }

        [Test]
        public void A_rig_the_item_has_no_mesh_for_gets_no_model()
        {
            Assert.That(Hair.ModelPathFor(2), Is.Null);
            Assert.That(Hair.ModelPathFor(500), Is.Null);
        }

        [Test]
        public void An_item_without_model_paths_gets_no_model()
        {
            Assert.That(new ItemEntry { Id = 3000, EquipSlots = new[] { 2 } }.ModelPathFor(1), Is.Null);
        }

        [Test]
        public void An_item_equips_at_each_of_its_equip_slots_and_nowhere_else()
        {
            var sword = new ItemEntry { Id = 1, EquipSlots = new[] { 9, 6 } };

            Assert.That(sword.CanEquipAt(9), Is.True);
            Assert.That(sword.CanEquipAt(6), Is.True);
            Assert.That(sword.CanEquipAt(2), Is.False);
        }

        [Test]
        public void An_item_without_equip_slots_equips_nowhere()
        {
            Assert.That(new ItemEntry { Id = 3000 }.CanEquipAt(0), Is.False);
        }
    }
}
