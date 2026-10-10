using System;
using System.IO;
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
        private const string BaseId = "top:base";

        private const string ChildId = "test:child";

        private const string FontPath = "fonts/variable.ttf";

        private const string CursorPath = "cursors/normal.png";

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
        public async Task A_theme_that_extends_the_first_party_base_and_gives_only_the_eight_roles_is_complete()
        {
            var themes = FindThemesFolder();
            var source = new MemoryContentSource();

            var folder = new FolderContentSource(themes);

            foreach (var path in folder.List(""))
            {
                source.Add(path, await folder.Read(path));
            }

            source.Add("roles/theme.json", Encoding.UTF8.GetBytes(new JsonObject
            {
                ["id"] = "test:roles",
                ["extends"] = "top:base",
                ["colors"] = new JsonObject
                {
                    ["surface.window"] = "#202020",
                    ["surface.field"] = "#101010",
                    ["surface.raised"] = "#303030",
                    ["ink"] = "#f0f0f0",
                    ["accent.normal"] = "#ffd35c",
                    ["text.on-accent"] = "#1c1604",
                    ["destructive.normal"] = "#c9483a",
                    ["shadow"] = "#000000"
                }
            }.ToJsonString()));

            using var log = new CaptureLog();

            var loaded = await ThemeLoader.Load(source);

            Assert.That(log.Errors, Is.Empty);
            Assert.That(loaded.Select(theme => theme.Id), Is.EquivalentTo(new[] { "top:navy", "top:porcelain", "test:roles" }));
        }

        [Test]
        public async Task An_abstract_theme_is_not_in_the_selectable_themes()
        {
            var themes = await ThemeLoader.Load(Source(Base(), Child()));

            Assert.That(themes.Select(theme => theme.Id), Is.EqualTo(new[] { ChildId }));
        }

        [Test]
        public async Task A_palette_group_makes_the_theme_not_selectable_and_the_error_names_the_group()
        {
            var child = Child();

            child["palette"] = new JsonObject { ["gold"] = "#ffd35c" };

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}:").And.Contain("palette"));
        }

        [Test]
        public async Task A_colour_value_with_a_slash_alpha_makes_the_theme_not_selectable_and_the_error_names_the_key()
        {
            var child = Child();

            child["colors"]![ThemeRegistry.AccentHover.Name] = "#ffd35c / 0.4";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key accent.hover:"));
        }

        [Test]
        public async Task A_key_reference_in_the_extended_theme_resolves_against_the_selected_theme()
        {
            var parent = Base();
            var child = Child();

            parent["colors"] = new JsonObject { [ThemeRegistry.AccentHover.Name] = "{accent.normal}" };
            child["colors"]![ThemeRegistry.AccentNormal.Name] = "#aabbcc";
            child["colors"]!.AsObject().Remove(ThemeRegistry.AccentHover.Name);

            var theme = await LoadOne(parent, child);

            Assert.That(theme.Get(ThemeRegistry.AccentHover), Is.EqualTo(Color.FromHtml("#aabbcc")));
        }

        [Test]
        public async Task A_child_that_changes_ink_changes_the_text_values_that_the_extended_theme_declares()
        {
            var parent = Base();
            var child = Child();

            parent["colors"] = new JsonObject
            {
                [ThemeRegistry.TextPrimary.Name] = "{ink}",
                [ThemeRegistry.TextSecondary.Name] = "alpha({ink}, 0.4)"
            };
            child["colors"]![ThemeRegistry.Ink.Name] = "#aabbcc";
            child["colors"]!.AsObject().Remove(ThemeRegistry.TextPrimary.Name);
            child["colors"]!.AsObject().Remove(ThemeRegistry.TextSecondary.Name);

            var theme = await LoadOne(parent, child);

            Assert.That(theme.Get(ThemeRegistry.TextPrimary), Is.EqualTo(Color.FromHtml("#aabbcc")));
            Assert.That(theme.Get(ThemeRegistry.TextSecondary), Is.EqualTo(Color.FromHtml("#aabbcc66")));
        }

        [TestCase("alpha(#ff0000, 0.4)", "ff000066")]
        [TestCase("mix(#ff0000, #0000ff, 0.25)", "4000bfff")]
        [TestCase("mix(#ff000033, #0000ff33, 0.25)", "4000bfff")]
        [TestCase("lighten(#808080, 0.1)", "9e9e9eff")]
        [TestCase("lighten(#ffffff80, 0.5)", "ffffff80")]
        [TestCase("darken(#9e9e9e, 0.1)", "808080ff")]
        [TestCase("darken(#808080, 2)", "000000ff")]
        [TestCase("alpha(mix(#ffffff, lighten(#000000, 0), 0.25), 0.4)", "40404066")]
        [TestCase("alpha({accent.normal}, 0.4)", "aabbcc66")]
        [TestCase(" alpha( {accent.normal} ,0.4 ) ", "aabbcc66")]
        public async Task A_colour_function_gives_the_derived_colour(string expression, string expected)
        {
            var child = Child();

            child["colors"]![ThemeRegistry.AccentNormal.Name] = "#aabbcc";
            child["colors"]![ThemeRegistry.AccentHover.Name] = expression;

            var theme = await LoadOne(Base(), child);

            Assert.That(theme.Get(ThemeRegistry.AccentHover).ToHtml(), Is.EqualTo(expected));
        }

        [TestCase("alpha(#ff0000)")]
        [TestCase("alpha(#ff0000, 2)")]
        [TestCase("mix(#ff0000, #0000ff, -0.5)")]
        [TestCase("shade(#ff0000, 0.5)")]
        [TestCase("alpha(#ff0000, 0.5) #00ff00")]
        [TestCase("{accent.normal")]
        [TestCase("#ff00")]
        [TestCase("##ff0000")]
        public async Task A_colour_value_that_is_not_valid_makes_the_theme_not_selectable(string expression)
        {
            var child = Child();

            child["colors"]![ThemeRegistry.AccentHover.Name] = expression;

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key accent.hover:"));
        }

        [Test]
        public async Task Colour_keys_that_reference_each_other_make_the_theme_not_selectable_and_the_error_names_the_keys()
        {
            var child = Child();

            child["colors"]![ThemeRegistry.AccentNormal.Name] = "{accent.hover}";
            child["colors"]![ThemeRegistry.AccentHover.Name] = "lighten({accent.normal}, 0.1)";
            child["colors"]![ThemeRegistry.AccentDisabled.Name] = "alpha({accent.hover}, 0.4)";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Exactly(1).Items, string.Join(", ", log.Errors));
            Assert.That(log.Errors[0], Does.StartWith($"theme {ChildId}:")
                .And.Contain("accent.normal -> accent.hover -> accent.normal"));
        }

        [Test]
        public async Task A_reference_to_an_unknown_key_makes_the_theme_not_selectable()
        {
            var child = Child();

            child["colors"]![ThemeRegistry.AccentHover.Name] = "lighten({not.a.key}, 0.1)";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key accent.hover:").And.Contain("not.a.key"));
        }

        [Test]
        public async Task A_reference_to_a_key_of_another_group_makes_the_theme_not_selectable()
        {
            var child = Child();

            child["colors"]![ThemeRegistry.AccentHover.Name] = $"{{{ThemeRegistry.WindowRadius.Name}}}";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key accent.hover:")
                .And.Contain(ThemeRegistry.WindowRadius.Name));
        }

        [Test]
        public async Task A_data_key_that_references_a_key_that_is_not_a_data_key_makes_the_theme_not_selectable()
        {
            var child = Child();

            child["colors"]![ThemeRegistry.HealthHigh.Name] = "{accent.normal}";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key {ThemeRegistry.HealthHigh.Name}:")
                .And.Contain("accent.normal"));
        }

        [Test]
        public async Task A_data_key_can_reference_another_data_key()
        {
            var child = Child();

            child["colors"]![ThemeRegistry.HealthLow.Name] = "#aabbcc";
            child["colors"]![ThemeRegistry.HealthHigh.Name] = $"{{{ThemeRegistry.HealthLow.Name}}}";

            var theme = await LoadOne(Base(), child);

            Assert.That(theme.Get(ThemeRegistry.HealthHigh), Is.EqualTo(Color.FromHtml("#aabbcc")));
        }

        [Test]
        public async Task A_theme_without_the_first_party_base_in_its_chain_is_not_selectable()
        {
            var other = Base();
            var child = Child();

            other["id"] = "test:other";
            child["extends"] = "test:other";

            using var log = new CaptureLog();

            var source = Source(Base(), child);

            source.Add("other/theme.json", Encoding.UTF8.GetBytes(other.ToJsonString()));
            source.Add("other/" + FontPath, [0]);
            source.Add("other/" + CursorPath, [0]);

            var themes = await ThemeLoader.Load(source);

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}:").And.Contain(BaseId));
        }

        [Test]
        public async Task An_incomplete_theme_is_not_selectable_and_its_error_lists_the_missing_keys_of_each_group()
        {
            var parent = Base();
            var child = Child();

            parent["shapes"]!.AsObject().Remove(ThemeRegistry.BorderWidth.Name);
            parent["fonts"]!.AsObject().Remove(ThemeRegistry.Caps.Name);
            child["colors"]!.AsObject().Remove(ThemeRegistry.TextPrimary.Name);
            child["colors"]!.AsObject().Remove(ThemeRegistry.WindowBorder.Name);

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(parent, child));
            var errors = log.Errors.Where(error => error.StartsWith($"theme {ChildId}")).ToList();

            Assert.That(themes, Is.Empty);
            Assert.That(errors, Has.Count.EqualTo(1), string.Join(", ", log.Errors));
            Assert.That(errors[0], Does.Contain("colors [text.primary, window.border]"));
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

        [Test]
        public async Task A_size_must_be_a_whole_number()
        {
            var child = Child();

            child["shapes"] = new JsonObject { [ThemeRegistry.BorderWidth.Name] = 0.5 };

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}"));
        }

        [TestCase("../base/" + FontPath)]
        [TestCase("/base/" + FontPath)]
        [TestCase("C:/base/" + FontPath)]
        [TestCase("fonts/x ")]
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

        [Test]
        public async Task A_cursor_key_that_a_theme_does_not_give_takes_the_value_of_its_fallback_key()
        {
            var child = Child();

            child["cursors"] = new JsonObject { [ThemeRegistry.CursorActive.Name] = Cursor("cursors/active.png") };

            var theme = await LoadOne(Base(), child, "child/cursors/active.png");

            Assert.That(theme.Get(ThemeRegistry.CursorClick).ImagePath, Is.EqualTo("child/cursors/active.png"));
        }

        [Test]
        public async Task A_cursor_key_with_no_value_in_its_fallback_chain_takes_the_normal_cursor()
        {
            var theme = await LoadOne(Base(), Child());

            Assert.That(theme.Get(ThemeRegistry.CursorWait).ImagePath, Is.EqualTo("base/" + CursorPath));
            Assert.That(theme.Get(ThemeRegistry.CursorClick).ImagePath, Is.EqualTo("base/" + CursorPath));
        }

        [Test]
        public async Task A_cursor_value_has_the_fields_of_the_cursor_file()
        {
            var parent = Base();

            parent["cursors"]![ThemeRegistry.CursorWait.Name] = new JsonObject
            {
                ["image"] = CursorPath,
                ["frame"] = new JsonArray(32, 32),
                ["hotspot"] = new JsonArray(new JsonArray(1, 2), new JsonArray(3, 4)),
                ["steps"] = new JsonArray(0, 1, 0),
                ["ms"] = new JsonArray(100, 200, 300)
            };

            var cursor = (await LoadOne(parent, Child())).Get(ThemeRegistry.CursorWait);

            Assert.That(cursor.FrameSize, Is.EqualTo(new Vector2I(32, 32)));
            Assert.That(cursor.Hotspots, Is.EqualTo(new[] { new Vector2I(1, 2), new Vector2I(3, 4) }));
            Assert.That(cursor.Steps, Is.EqualTo(new[] { 0, 1, 0 }));
            Assert.That(cursor.Durations, Is.EqualTo(new[] { 100, 200, 300 }));
        }

        [Test]
        public async Task A_cursor_step_cannot_point_past_the_hotspots()
        {
            var child = Child();

            child["cursors"] = new JsonObject
            {
                [ThemeRegistry.CursorWait.Name] = new JsonObject
                {
                    ["image"] = CursorPath,
                    ["frame"] = new JsonArray(32, 32),
                    ["hotspot"] = new JsonArray(new JsonArray(1, 2), new JsonArray(3, 4)),
                    ["steps"] = new JsonArray(0, 2)
                }
            };

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child, "child/" + CursorPath));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}, key {ThemeRegistry.CursorWait.Name}:"));
        }

        [Test]
        public async Task A_theme_that_gives_one_cursor_key_changes_only_that_cursor()
        {
            var parent = Base();

            parent["cursors"]![ThemeRegistry.CursorDrag.Name] = Cursor("cursors/drag.png");

            var child = Child();

            child["cursors"] = new JsonObject { [ThemeRegistry.CursorWait.Name] = Cursor("cursors/wait.png") };

            var parentTheme = await LoadOne(parent, Child(), "base/cursors/drag.png");
            var childTheme = await LoadOne(parent, child, "base/cursors/drag.png", "child/cursors/wait.png");

            foreach (var key in ThemeRegistry.All.OfType<CursorStateKey>().Where(key => key != ThemeRegistry.CursorWait))
            {
                AssertSameCursor(childTheme.Get(key), parentTheme.Get(key), key.Name);
            }

            Assert.That(childTheme.Get(ThemeRegistry.CursorWait).ImagePath, Is.EqualTo("child/cursors/wait.png"));
            Assert.That(parentTheme.Get(ThemeRegistry.CursorWait).ImagePath, Is.EqualTo("base/" + CursorPath));
        }

        [Test]
        public async Task A_theme_that_gives_only_the_normal_cursor_shows_it_for_every_cursor_key()
        {
            var theme = await LoadOne(Base(), Child());

            foreach (var key in ThemeRegistry.All.OfType<CursorStateKey>())
            {
                AssertSameCursor(theme.Get(key), theme.Get(ThemeRegistry.CursorNormal), key.Name);
            }
        }

        [Test]
        public async Task A_cursor_with_a_duration_for_each_step_and_another_number_of_steps_is_not_selectable()
        {
            var parent = Base();
            var cursor = Cursor(CursorPath);

            cursor["steps"] = new JsonArray(0, 1);
            cursor["ms"] = new JsonArray(100, 100, 100);
            parent["cursors"]![ThemeRegistry.CursorWait.Name] = cursor;

            using var log = new CaptureLog();

            Assert.That(await ThemeLoader.Load(Source(parent, Child())), Is.Empty);
            Assert.That(log.Errors, Has.Some.Contain("same number of steps"));
        }

        [Test]
        public async Task The_files_of_a_theme_include_the_images_of_its_cursors()
        {
            var source = Source(Base(), Child());
            var theme = await LoadOne(Base(), Child());

            var files = await ThemeContext.ReadFiles(theme, source);

            Assert.That(files.Keys, Does.Contain("base/" + CursorPath));
        }

        [Test]
        public async Task A_theme_with_no_normal_cursor_is_not_selectable()
        {
            var parent = Base();

            parent["cursors"]!.AsObject().Remove(ThemeRegistry.CursorNormal.Name);

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(parent, Child()));
            var errors = log.Errors.Where(error => error.StartsWith($"theme {ChildId}")).ToList();

            Assert.That(themes, Is.Empty);
            Assert.That(errors, Has.Count.EqualTo(1), string.Join(", ", log.Errors));
            Assert.That(errors[0], Does.Contain("cursors [normal]"));
        }

        [Test]
        public async Task A_cursor_path_resolves_against_the_folder_of_the_theme_that_declares_it()
        {
            var child = Child();

            child["cursors"] = new JsonObject { [ThemeRegistry.CursorWait.Name] = Cursor(CursorPath) };

            var theme = await LoadOne(Base(), child, "child/" + CursorPath);

            Assert.That(theme.Get(ThemeRegistry.CursorWait).ImagePath, Is.EqualTo("child/" + CursorPath));
            Assert.That(theme.Get(ThemeRegistry.CursorNormal).ImagePath, Is.EqualTo("base/" + CursorPath));
        }

        [Test]
        public async Task A_key_that_the_game_does_not_know_gives_a_warning_and_the_theme_still_loads()
        {
            var child = Child();

            child["colors"]!["not.a.key"] = "#102030";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes.Select(theme => theme.Id), Is.EqualTo(new[] { ChildId }));
            Assert.That(log.Errors, Is.Empty);
            Assert.That(log.Warnings, Has.Some.StartsWith($"theme {ChildId}, key not.a.key:"));
        }

        [Test]
        public async Task A_theme_that_extends_a_theme_that_is_not_available_is_not_selectable()
        {
            var child = Child();

            child["extends"] = "test:missing";

            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(Base(), child));

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.StartsWith($"theme {ChildId}:").And.Contain("test:missing"));
        }

        [Test]
        public async Task Themes_that_extend_each_other_are_not_selectable()
        {
            var first = Child();
            var second = Child();

            second["id"] = "test:second";
            second["extends"] = ChildId;
            first["extends"] = "test:second";

            using var log = new CaptureLog();

            var source = Source(Base(), first);

            source.Add("second/theme.json", Encoding.UTF8.GetBytes(second.ToJsonString()));

            var themes = await ThemeLoader.Load(source);

            Assert.That(themes, Is.Empty);
            Assert.That(log.Errors, Has.Some.Contain("extend each other"));
        }

        [Test]
        public async Task When_two_themes_have_the_same_id_the_earlier_one_is_used()
        {
            var later = Child();

            later["shapes"] = new JsonObject { [ThemeRegistry.ButtonRadius.Name] = 7 };

            using var log = new CaptureLog();

            var source = Source(Base(), Child());

            source.Add("zlater/theme.json", Encoding.UTF8.GetBytes(later.ToJsonString()));

            var theme = (await ThemeLoader.Load(source)).Single();

            Assert.That(theme.Get(ThemeRegistry.ButtonRadius), Is.EqualTo(1));
            Assert.That(log.Errors, Has.Some.Contain(ChildId).And.Contain("same id"));
        }

        private static async Task<ResolvedTheme> LoadOne(JsonObject parent, JsonObject child, params string[] files)
        {
            using var log = new CaptureLog();

            var themes = await ThemeLoader.Load(Source(parent, child, files));

            Assert.That(log.Errors, Is.Empty);

            return themes.Single();
        }

        private static void AssertSameCursor(ThemeCursor actual, ThemeCursor expected, string key)
        {
            Assert.That(actual.ImagePath, Is.EqualTo(expected.ImagePath), key);
            Assert.That(actual.FrameSize, Is.EqualTo(expected.FrameSize), key);
            Assert.That(actual.Hotspots, Is.EqualTo(expected.Hotspots), key);
            Assert.That(actual.Steps, Is.EqualTo(expected.Steps), key);
            Assert.That(actual.Durations, Is.EqualTo(expected.Durations), key);
        }

        private static MemoryContentSource Source(JsonObject parent, JsonObject child, params string[] files)
        {
            var source = new MemoryContentSource();

            source.Add("base/theme.json", Encoding.UTF8.GetBytes(parent.ToJsonString()));
            source.Add("child/theme.json", Encoding.UTF8.GetBytes(child.ToJsonString()));
            source.Add("base/" + FontPath, [0]);
            source.Add("base/" + CursorPath, [0]);

            foreach (var file in files)
            {
                source.Add(file, [0]);
            }

            return source;
        }

        private static string FindThemesFolder()
        {
            for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, "Top.slnx")))
                {
                    return Path.Combine(folder.FullName, "src", "Top.Client", "UI", "Theming", "Themes");
                }
            }

            throw new FileNotFoundException("the repository root is not above the test folder");
        }

        private static JsonObject Base()
        {
            var fonts = new JsonObject();
            var shapes = new JsonObject();
            var cursors = new JsonObject { [ThemeRegistry.CursorNormal.Name] = Cursor(CursorPath) };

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

            return new JsonObject { ["id"] = BaseId, ["abstract"] = true, ["fonts"] = fonts, ["shapes"] = shapes, ["cursors"] = cursors };
        }

        private static JsonObject Cursor(string image)
        {
            return new JsonObject { ["image"] = image, ["frame"] = new JsonArray(32, 32), ["hotspot"] = new JsonArray(0, 0) };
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
