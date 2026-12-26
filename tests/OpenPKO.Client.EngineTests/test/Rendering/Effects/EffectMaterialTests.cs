using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Rendering.Effects;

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

    [TestCase(false, "cull_back")]
    [TestCase(true, "cull_disabled")]
    public void A_blended_effect_mesh_hides_its_back_faces_unless_it_is_double_sided(bool isDoubleSided, string mode)
    {
        var key = new DrawKey("models/effect/angel_wing1.glb", "textures/effect/ffr.png", BlendClass.Normal,
            Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);
        var material = EffectMaterial.Create(key, new PlaceholderTexture2D(), isDoubleSided: isDoubleSided);

        AssertThat(material.Shader.Code).Contains($", {mode},");
    }

    [TestCase]
    public void The_shaders_of_an_effect_mesh_are_the_ones_its_material_takes_with_and_without_a_clip()
    {
        var key = new DrawKey("models/effect/gelf.glb", "textures/effect/ffr.png", BlendClass.Additive,
            Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);
        var frames = new PlaceholderTexture2D();
        var taken = new[]
        {
            EffectMaterial.Create(key, new PlaceholderTexture2D()).Shader,
            EffectMaterial.Create(key, new PlaceholderTexture2D(), new EffectMeshClip(frames, 1f, false)).Shader,
            EffectMaterial.Create(key, new PlaceholderTexture2D(), new EffectMeshClip(frames, 1f, true)).Shader,
            EffectMaterial.Create(key, new PlaceholderTexture2D(), isDoubleSided: true).Shader,
            EffectMaterial.Create(key, new PlaceholderTexture2D(), new EffectMeshClip(frames, 1f, false), true).Shader,
            EffectMaterial.Create(key, new PlaceholderTexture2D(), new EffectMeshClip(frames, 1f, true), true).Shader
        };

        AssertThat(EffectMaterial.ShaderList(key).ToArray()).ContainsExactly(taken);
    }

    [TestCase]
    public void A_built_in_mesh_has_one_shader()
    {
        var key = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/ffr.png", BlendClass.Additive,
            Billboard: true, BaseMaterial3D.TextureFilterEnum.Linear);

        AssertThat(EffectMaterial.ShaderList(key).ToArray())
            .ContainsExactly(EffectMaterial.Create(key, new PlaceholderTexture2D()).Shader);
    }
}
