using System.IO;
using System.Text;
using NUnit.Framework;
using OpenPKO.Legacy.Tables.Custom;

namespace OpenPKO.Legacy.Tables.Tests
{
    public class NameFilterScriptTests
    {
        [Test]
        public void The_name_table_is_each_text_that_the_script_adds_to_it_in_script_order()
        {
            var script = Read("UI_AddFilterTextToNameTable\t(\"GM\")\r\n"
                              + "UI_AddFilterTextToDialogTable\t(\"fool\")\r\n"
                              + "-- UI_AddFilterTextToNameTable(\"commented\")\r\n"
                              + "UI_AddFilterTextToNameTable(\"gm\")\r\n");

            Assert.That(script.NameTexts, Is.EqualTo(new[] { "GM", "gm" }));
        }

        [Test]
        public void An_empty_script_adds_no_text()
        {
            Assert.That(Read(string.Empty).NameTexts, Is.Empty);
        }

        private static NameFilterScript Read(string text)
        {
            using var stream = new MemoryStream(Encoding.ASCII.GetBytes(text));

            return NameFilterScript.Read(stream);
        }
    }
}
