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

    [TestCase(BlendClass.Normal, "blend_mix")]
    [TestCase(BlendClass.Additive, "blend_add")]
    [TestCase(BlendClass.AdditiveColor, "blend_add")]
    [TestCase(BlendClass.AdditiveInverse, "blend_add")]
    [TestCase(BlendClass.Premultiplied, "blend_premul_alpha")]
    [TestCase(BlendClass.Screen, "blend_premul_alpha")]
    public void Each_blend_class_draws_with_its_blend_mode(BlendClass blend, string mode)
    {
        AssertThat(ShaderCode(blend)).Contains($"render_mode {mode},");
    }

    [TestCase(BlendClass.Additive, "EFFECT_ADDITIVE")]
    [TestCase(BlendClass.AdditiveColor, "EFFECT_ADDITIVE")]
    [TestCase(BlendClass.AdditiveColor, "EFFECT_ADDITIVE_COLOR")]
    [TestCase(BlendClass.AdditiveInverse, "EFFECT_ADDITIVE")]
    [TestCase(BlendClass.AdditiveInverse, "EFFECT_ADDITIVE_INVERSE")]
    [TestCase(BlendClass.Screen, "EFFECT_SCREEN")]
    public void Each_blend_class_selects_its_shader_variant(BlendClass blend, string define)
    {
        AssertThat(ShaderCode(blend)).Contains($"#define {define}\n");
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
