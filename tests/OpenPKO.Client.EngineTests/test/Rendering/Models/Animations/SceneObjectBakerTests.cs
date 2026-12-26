using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Animations;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Rendering.Models.Animations;

[TestSuite]
[RequireGodotRuntime]
public class SceneObjectBakerTests
{
    private const string Fairy = "models/effect/gelf.glb";

    private const int FairyKeyCount = 17;

    private const int FirstFrameRow = 1;

    private const int MiddleFrame = 8;

    private const float FramesPerSecond = 30f;

    [TestCase]
    public async Task A_fairy_bake_moves_its_wings_and_closes_the_loop_with_frame_0()
    {
        var factory = TestContent.ServerContent.ModelFactory;

        await factory.Import(Fairy, ImportLevel.Needed, default);

        var loop = SceneObjectBaker.BakeLoop(AutoFree(factory.Instantiate(Fairy)!)!, Fairy)!;
        var image = loop.Frames.GetImage();

        AssertThat(loop.Length).IsEqualApprox(FairyKeyCount / FramesPerSecond, 0.0001f);
        AssertThat(image.GetHeight()).IsEqual(FirstFrameRow + FairyKeyCount + 1);
        AssertThat(ReadRow(image, FirstFrameRow + MiddleFrame)).IsNotEqual(ReadRow(image, FirstFrameRow));
        AssertThat(ReadRow(image, FirstFrameRow + FairyKeyCount)).IsEqual(ReadRow(image, FirstFrameRow));
    }

    private static Color[] ReadRow(Image image, int row)
    {
        return Enumerable.Range(0, image.GetWidth()).Select(column => image.GetPixel(column, row)).ToArray();
    }
}
