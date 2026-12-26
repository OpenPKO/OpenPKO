using System.Threading.Tasks;
using GdUnit4;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Rendering.Effects;

[TestSuite]
[RequireGodotRuntime]
public class EffectMeshTests
{
    private const string UvAnimatedMesh = "models/effect/slx.glb";

    private const string WingMesh = "models/effect/angel_wing1.glb";

    private const string OneSidedMesh = "models/effect/ice.glb";

    private const int UvFrameCount = 31;

    private const float FirstOffsetV = 6.799966f;

    private const int FirstFrameRow = 1;

    private const float FramesPerSecond = 30f;

    [TestCase]
    public async Task A_uv_animated_mesh_bakes_its_offsets_and_holds_the_last_frame()
    {
        var factory = TestContent.ServerContent.ModelFactory;

        await factory.Import(UvAnimatedMesh, ImportLevel.Needed, default);

        var clip = EffectMesh.Create(AutoFree(factory.Instantiate(UvAnimatedMesh)!)!, UvAnimatedMesh)!.Clip!;
        var image = clip.BoneFrames.GetImage();
        var closingRow = FirstFrameRow + UvFrameCount;

        AssertThat(clip.MovesUv).IsTrue();
        AssertThat(clip.Length).IsEqualApprox(UvFrameCount / FramesPerSecond, 0.0001f);
        AssertThat(image.GetHeight()).IsEqual(closingRow + 1);
        AssertThat(image.GetPixel(0, FirstFrameRow).G).IsEqualApprox(FirstOffsetV, 0.0001f);
        AssertThat(image.GetPixel(0, closingRow)).IsEqual(image.GetPixel(0, closingRow - 1));
    }

    [TestCase(WingMesh, true)]
    [TestCase(OneSidedMesh, false)]
    public async Task An_effect_mesh_is_double_sided_when_its_model_is(string contentPath, bool isDoubleSided)
    {
        var factory = TestContent.ServerContent.ModelFactory;

        await factory.Import(contentPath, ImportLevel.Needed, default);

        var mesh = EffectMesh.Create(AutoFree(factory.Instantiate(contentPath)!)!, contentPath)!;

        AssertThat(mesh.IsDoubleSided).IsEqual(isDoubleSided);
    }
}
