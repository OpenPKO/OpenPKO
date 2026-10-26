using GdUnit4;
using Godot;
using Top.Client.Rendering.Effects;
using Top.Contracts.Assets.Effects;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Rendering.Effects;

[TestSuite]
[RequireGodotRuntime]
public class EffectMaterialTests
{
    private static string ShaderCode(BlendClass blend, bool alpha = true)
    {
        var key = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/ffr.png", blend, Billboard: false,
            BaseMaterial3D.TextureFilterEnum.Linear, alpha);

        return EffectMaterial.Create(key, new PlaceholderTexture2D()).Shader.Code;
    }

    [TestCase(BlendClass.AdditiveColor)]
    [TestCase(BlendClass.Premultiplied)]
    [TestCase(BlendClass.Screen)]
    public void A_sub_effect_with_alpha_off_draws_opaque_with_no_blend_variant(BlendClass blend)
    {
        AssertThat(ShaderCode(blend, alpha: false))
            .Contains("render_mode blend_mix,")
            .Contains("#define EFFECT_OPAQUE\n")
            .NotContains("EFFECT_ADDITIVE")
            .NotContains("EFFECT_SCREEN");
    }

    [TestCase(false, "EFFECT_ANIMATED")]
    [TestCase(true, "EFFECT_UV_ANIMATED")]
    public void An_animated_effect_mesh_selects_its_clip_variant(bool movesUv, string define)
    {
        var key = new DrawKey("models/effect/gelf.glb", "textures/effect/ffr.png", BlendClass.Additive,
            Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);
        var frames = new PlaceholderTexture2D();
        var material = EffectMaterial.Create(key, new PlaceholderTexture2D(), new EffectMeshClip(frames, 1f, movesUv));

        AssertThat(material.Shader.Code).Contains($"#define {define}\n");
        AssertThat(material.GetShaderParameter("bone_frames").As<Texture2D>()).IsSame(frames);
    }
}
