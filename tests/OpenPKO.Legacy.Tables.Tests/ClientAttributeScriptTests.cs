using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Tables.Custom;

namespace OpenPKO.Legacy.Tables.Tests
{
    public class ClientAttributeScriptTests
    {
        [Test]
        public void Reads_the_portrait_camera_that_the_script_sets_for_each_character_type()
        {
            using var stream = File.OpenRead(Fixtures.Path("lua/CharacterConf.clu"));

            var cameras = ClientAttributeScript.Read(stream).Attributes.ToDictionary(attribute => attribute.Key,
                attribute => new Camera(attribute.Value.PortraitAngle, attribute.Value.PortraitDistance,
                    attribute.Value.PortraitHeight));

            Assert.That(cameras, Has.Count.EqualTo(62));
            Assert.That(cameras[0], Is.EqualTo(new Camera(30, 3f, 0.6f)), "a direct call");
            Assert.That(cameras[789], Is.EqualTo(new Camera(357, 15f, 3f)), "a type the script sets through a group");
            Assert.That(cameras[851], Is.EqualTo(new Camera(19, 3f, 0.6f)),
                "the last type of a group with a trailing comma");
            Assert.That(cameras[289], Is.EqualTo(new Camera(14, 7.5f, 2.4f)), "a later call overwrites an earlier one");
        }

        private record Camera(int Angle, float Distance, float Height);
    }
}
