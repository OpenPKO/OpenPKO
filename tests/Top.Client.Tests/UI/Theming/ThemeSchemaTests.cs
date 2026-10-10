using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using NUnit.Framework;
using Top.Client.UI.Theming;

namespace Top.Client.Tests.UI.Theming
{
    public class ThemeSchemaTests
    {
        [Test]
        public void The_committed_schema_is_the_schema_that_the_registry_generates()
        {
            var committed = File.ReadAllText(FindThemePath("theme.schema.json"));

            Assert.That(committed.ReplaceLineEndings("\n"), Is.EqualTo(GenerateSchema()),
                "run Tools > Regenerate first-party themes in the Godot editor");
        }

        [Test]
        public void Each_registry_key_is_in_the_schema_with_its_description()
        {
            var schema = JsonNode.Parse(GenerateSchema())!;

            foreach (var key in ThemeRegistry.All)
            {
                var entry = schema["properties"]![key.Group.ToString().ToLowerInvariant()]!["properties"]![key.Name];

                Assert.That(entry, Is.Not.Null, key.Name);
                Assert.That(entry!["description"]!.GetValue<string>(), Does.StartWith(key.Description), key.Name);
            }
        }

        [Test]
        public void The_description_of_each_font_key_states_that_a_wider_font_can_overflow_fixed_slots()
        {
            var schema = JsonNode.Parse(GenerateSchema())!;

            foreach (var key in ThemeRegistry.All.OfType<FontKey>())
            {
                var description = schema["properties"]!["fonts"]!["properties"]![key.Name]!["description"]!
                    .GetValue<string>();

                Assert.That(description, Does.Contain("can overflow fixed slots"), key.Name);
            }
        }

        [Test]
        public void The_description_of_each_colour_key_gives_its_base_value_or_states_that_it_is_a_role()
        {
            var schema = JsonNode.Parse(GenerateSchema())!;
            var baseColors = JsonNode.Parse(File.ReadAllBytes(FindThemePath("base", "theme.json")))!["colors"]!;

            Assert.That(schema["properties"]!["colors"]!["properties"]![ThemeRegistry.Ink.Name]!["description"]!
                .GetValue<string>(), Does.EndWith(" Role."));

            foreach (var key in ThemeRegistry.All.OfType<ColorKey>().Where(key => baseColors[key.Name] != null))
            {
                var description = schema["properties"]!["colors"]!["properties"]![key.Name]!["description"]!
                    .GetValue<string>();

                Assert.That(description, Does.EndWith($" Base value: {baseColors[key.Name]}."), key.Name);
            }
        }

        private static string GenerateSchema()
        {
            return ThemeSchema.Generate(File.ReadAllBytes(FindThemePath("base", "theme.json")));
        }

        private static string FindRepositoryPath(params string[] parts)
        {
            for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, "Top.slnx")))
                {
                    return Path.Combine([folder.FullName, ..parts]);
                }
            }

            throw new FileNotFoundException("the repository root is not above the test folder");
        }

        private static string FindThemePath(params string[] parts)
        {
            return FindRepositoryPath(["src", "Top.Client", "UI", "Theming", "Themes", ..parts]);
        }
    }
}
