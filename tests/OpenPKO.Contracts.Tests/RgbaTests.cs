using Newtonsoft.Json;
using NUnit.Framework;

namespace OpenPKO.Contracts.Tests
{
    public class RgbaTests
    {
        [Test]
        public void A_color_writes_as_a_hex_string_with_alpha_last()
        {
            Assert.That(JsonConvert.SerializeObject(new Rgba(255, 128, 10, 64)), Is.EqualTo("\"#FF800A40\""));
        }

        [Test]
        public void A_lowercase_hex_string_reads_the_same()
        {
            Assert.That(JsonConvert.DeserializeObject<Rgba>("\"#ff800a40\""), Is.EqualTo(new Rgba(255, 128, 10, 64)));
        }

        [TestCase("\"#FF800A\"")]
        [TestCase("\"FF800A40\"")]
        [TestCase("\"#FF800AZZ\"")]
        [TestCase("12")]
        public void A_value_that_is_not_eight_hex_digits_does_not_read(string json)
        {
            Assert.Throws<JsonSerializationException>(() => JsonConvert.DeserializeObject<Rgba>(json));
        }
    }
}
