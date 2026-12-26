using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using OpenPKO.Client.Core;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Core;

[TestSuite]
[RequireGodotRuntime]
public class ResourceContentSourceTests
{
    private readonly ResourceContentSource _source = new ResourceContentSource("res://UI/Theming/Themes");

    [TestCase]
    public void List_gives_the_paths_of_all_files_under_the_prefix()
    {
        AssertThat(_source.List("")).Contains("base/theme.json", "navy/theme.json", "base/fonts/Barlow-Bold.ttf");
        AssertThat(_source.List("navy")).ContainsExactly("navy/theme.json");
    }

    [TestCase]
    public void Exists_finds_a_file_and_not_a_folder()
    {
        AssertThat(_source.Exists("base/fonts/Barlow-Bold.ttf")).IsTrue();
        AssertThat(_source.Exists("base/fonts")).IsFalse();
        AssertThat(_source.Exists("base/missing.json")).IsFalse();
    }

    [TestCase]
    public async Task Read_gives_the_bytes_of_the_file()
    {
        var bytes = await _source.Read("navy/theme.json");

        AssertThat(bytes).IsEqual(File.ReadAllBytes(Godot.ProjectSettings.GlobalizePath(
            "res://UI/Theming/Themes/navy/theme.json")));
    }

    [TestCase]
    public void Open_gives_a_seekable_stream_of_the_file()
    {
        var bytes = File.ReadAllBytes(Godot.ProjectSettings.GlobalizePath("res://UI/Theming/Themes/navy/theme.json"));
        using var stream = _source.Open("navy/theme.json");
        var tail = new byte[8];

        stream.Position = stream.Length - tail.Length;
        stream.ReadExactly(tail);

        AssertThat(stream.Length).IsEqual(bytes.Length);
        AssertThat(tail).IsEqual(bytes[^tail.Length..]);
    }

    [TestCase]
    public void Open_of_a_missing_file_throws()
    {
        AssertThrown(() => _source.Open("base/missing.json")).IsInstanceOf<FileNotFoundException>();
    }

    [TestCase]
    public async Task Read_of_a_missing_file_throws()
    {
        (await AssertThrown(_source.Read("base/missing.json")))!.IsInstanceOf<FileNotFoundException>();
    }
}
