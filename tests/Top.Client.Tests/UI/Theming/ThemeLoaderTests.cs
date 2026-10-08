using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using NUnit.Framework;
using Top.Client.UI.Theming;
using Top.Content;

namespace Top.Client.Tests.UI.Theming
{
    public class ThemeLoaderTests
    {
        private const string BaseId = "test:base";

        private const string ChildId = "test:child";

        private const string FontPath = "fonts/variable.ttf";

        [Test]
        public async Task A_theme_takes_each_key_that_it_does_not_give_from_the_theme_that_it_extends()
        {
            var child = Child();

            child["shapes"] = new JsonObject { [ThemeRegistry.ButtonRadius.Name] = 4 };

            var theme = await LoadOne(Base(), child);

            Assert.That(theme.Get(ThemeRegistry.ButtonRadius), Is.EqualTo(4));
            Assert.That(theme.Get(ThemeRegistry.BorderWidth), Is.EqualTo(1));
        }

        [Test]
        public async Task An_abstract_theme_is_not_in_the_selectable_themes()
        {
            var themes = await ThemeLoader.Load(Source(Base(), Child()));

            Assert.That(themes.Select(theme => theme.Id), Is.EqualTo(new[] { ChildId }));
        }

        [Test]
        public async Task A_palette_reference_gives_the_palette_colour()
        {
            var child = Child();

            child["palette"] = new JsonObject { ["gold"] = "#ffd35c" };
            child["colors"]![ThemeRegistry.AccentNormal.Name] = "{gold}";

            var theme = await LoadOne(Base(), child);

            Assert.That(theme.Get(ThemeRegistry.AccentNormal), Is.EqualTo(Color.FromHtml("#ffd35c")));
        }

        [Test]
        public async Task A_palette_reference_with_alpha_gives_the_palette_colour_with_that_alpha()
        {
            var child = Child();

            child["palette"] = new JsonObject { ["gold"] = "#ffd35c" };
            child["colors"]![ThemeRegistry.AccentDisabled.Name] = "{gold} / 0.4";

            var theme = await LoadOne(Base(), child);

            Assert.That(theme.Get(ThemeRegistry.AccentDisabled), Is.EqualTo(Color.FromHtml("#ffd35c") with { A = 0.4f }));
        }

        [Test]
        public async Task A_child_cannot_refer_to_a_palette_name_of_the_theme_that_it_extends()
        {
            var parent = Base();
            var child = Child();

            parent["palette"] = new JsonObject { ["gold"] = "#ffd35c" };
            child["colors"]![ThemeRegistry.AccentNormal.Name] = "{gold}";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(parent, child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key accent.normal:"));
        }

        [Test]
        public async Task A_palette_entry_of_a_child_does_not_change_the_colours_of_the_theme_that_it_extends()
        {
            var parent = Base();
            var child = Child();

            parent["palette"] = new JsonObject { ["gold"] = "#111111" };
            parent["colors"] = new JsonObject { [ThemeRegistry.AccentNormal.Name] = "{gold}" };
            child["palette"] = new JsonObject { ["gold"] = "#222222" };
            child["colors"]!.AsObject().Remove(ThemeRegistry.AccentNormal.Name);

            var theme = await LoadOne(parent, child);

            Assert.That(theme.Get(ThemeRegistry.AccentNormal), Is.EqualTo(Color.FromHtml("#111111")));
        }

        [Test]
        public async Task An_incomplete_theme_is_not_selectable_and_its_error_lists_the_missing_keys_of_each_group()
        {
            var parent = Base();
            var child = Child();

            parent["shapes"]!.AsObject().Remove(ThemeRegistry.BorderWidth.Name);
            parent["fonts"]!.AsObject().Remove(ThemeRegistry.Caps.Name);
            child["colors"]!.AsObject().Remove(ThemeRegistry.TextPrimary.Name);
            child["colors"]!.AsObject().Remove(ThemeRegistry.FocusRing.Name);

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(parent, child));
            var errors = log.Errors.Where(error => error.StartsWith($"theme {ChildId}")).ToList();

            Assert.That(themes, Is.Empty);
            Assert.That(errors, Has.Count.EqualTo(1), string.Join(", ", log.Errors));
            Assert.That(errors[0], Does.Contain("colors [text.primary, focus.ring]"));
            Assert.That(errors[0], Does.Contain("fonts [caps]"));
            Assert.That(errors[0], Does.Contain("shapes [border.width]"));
        }

        [Test]
        public async Task A_path_resolves_against_the_folder_of_the_theme_that_declares_it()
        {
            var theme = await LoadOne(Base(), Child());

            Assert.That(theme.Get(ThemeRegistry.Body).VariableFile, Is.EqualTo("base/" + FontPath));
        }

        [Test]
        public async Task A_path_cannot_name_a_file_of_another_theme()
        {
            var child = Child();

            child["fonts"] = new JsonObject { [ThemeRegistry.Body.Name] = new JsonObject { ["file"] = FontPath } };

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key body:"));
        }

        [TestCase("../base/" + FontPath)]
        [TestCase("/base/" + FontPath)]
        [TestCase("C:/base/" + FontPath)]
        public async Task A_path_cannot_leave_the_folder_of_its_theme(string path)
        {
            var child = Child();

            child["fonts"] = new JsonObject { [ThemeRegistry.Body.Name] = new JsonObject { ["file"] = path } };

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key body:"));
        }

        [Test]
        public async Task A_font_with_one_file_for_each_weight_gives_the_file_of_each_weight()
        {
            var parent = Base();

            parent["fonts"]![ThemeRegistry.Body.Name] = new JsonObject
            {
                ["files"] = new JsonObject
                {
                    ["regular"] = FontPath,
                    ["medium"] = "fonts/medium.ttf",
                    ["semibold"] = "fonts/semibold.ttf",
                    ["bold"] = "fonts/bold.ttf"
                }
            };

            var theme = await LoadOne(parent, Child(), "base/fonts/medium.ttf", "base/fonts/semibold.ttf", "base/fonts/bold.ttf");

            Assert.That(theme.Get(ThemeRegistry.Body).Files[FontWeight.Regular], Is.EqualTo("base/" + FontPath));
            Assert.That(theme.Get(ThemeRegistry.Body).Files[FontWeight.Bold], Is.EqualTo("base/fonts/bold.ttf"));
        }

        private static async Task<ResolvedTheme> LoadOne(JsonObject parent, JsonObject child, params string[] files)
        {
            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(parent, child, files));

            Assert.That(log.Errors, Is.Empty);

            return themes.Single();
        }

        private static MemoryContentSource Source(JsonObject parent, JsonObject child, params string[] files)
        {
            var source = new MemoryContentSource();

            source.Add("base/theme.json", Encoding.UTF8.GetBytes(parent.ToJsonString()));
            source.Add("child/theme.json", Encoding.UTF8.GetBytes(child.ToJsonString()));
            source.Add("base/" + FontPath, [0]);

            foreach (var file in files)
            {
                source.Add(file, [0]);
            }

            return source;
        }

        private static JsonObject Base()
        {
            var fonts = new JsonObject();
            var shapes = new JsonObject();

            foreach (var key in ThemeRegistry.All)
            {
                switch (key)
                {
                    case FontKey:
                        fonts[key.Name] = new JsonObject { ["file"] = FontPath };
                        break;
                    case ShapeKey:
                        shapes[key.Name] = 1;
                        break;
                    case ShadowKey:
                        shapes[key.Name] = new JsonObject { ["offset"] = new JsonArray(0, 8), ["size"] = 20 };
                        break;
                }
            }

            return new JsonObject { ["id"] = BaseId, ["abstract"] = true, ["fonts"] = fonts, ["shapes"] = shapes };
        }

        private static JsonObject Child()
        {
            var colors = new JsonObject();

            foreach (var key in ThemeRegistry.All.OfType<ColorKey>())
            {
                colors[key.Name] = "#102030";
            }

            return new JsonObject { ["id"] = ChildId, ["name"] = "Child", ["extends"] = BaseId, ["colors"] = colors };
        }
    }
}
