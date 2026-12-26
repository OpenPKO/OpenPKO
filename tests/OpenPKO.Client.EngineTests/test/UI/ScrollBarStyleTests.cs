using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class ScrollBarStyleTests
{
    [TestCase]
    public async Task A_list_taller_than_its_box_shows_a_scroll_bar_with_a_width()
    {
        var scroll = new ScrollContainer
        {
            Theme = TestTheme.Navy, Size = new Vector2(200, 100), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };

        scroll.AddChild(new Control { CustomMinimumSize = new Vector2(100, 400) });
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(scroll);
        AutoFree(scroll);

        for (var frame = 0; frame < 3; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }

        var bar = scroll.GetVScrollBar();

        AssertThat(bar.Visible).IsTrue();
        AssertThat(bar.Size.X).IsGreaterEqual(4f);
    }
}
