using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Tables.Custom;

namespace OpenPKO.Legacy.Tables.Tests
{
    public class ItemLitTableTests
    {
        [Test]
        public void Reads_every_item_light_with_its_texture_animation_blend_and_opacity()
        {
            using var stream = File.OpenRead(Fixtures.Path("tables/item.lit"));
            var table = ItemLitTable.Read(stream);

            Assert.That(table.Items, Has.Count.EqualTo(5));
            Assert.That(table.Items[0].Lights, Is.Empty);
            Assert.That(table.Items[2].Lights, Has.Count.EqualTo(4));

            var light = table.Items[2].Lights[3];

            Assert.That(light.File, Is.EqualTo("blue.tga"));
            Assert.That(light.AnimationType, Is.EqualTo(5));
            Assert.That(light.TransparencyType, Is.EqualTo(1));
            Assert.That(light.Opacity, Is.EqualTo(1f));
            Assert.That(table.Items[3].Lights[0].File, Is.EqualTo("yellow.TGA"));
        }
    }
}
