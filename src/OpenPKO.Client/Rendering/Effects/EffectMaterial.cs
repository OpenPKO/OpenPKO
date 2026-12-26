using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public static class EffectMaterial
{
    private const string BodyPath = "res://Rendering/Assets/Effect.gdshaderinc";

    private const int BlendedPriority = 1;

    private const int AddedPriority = 2;

    private const int OverlayPriority = 3;

    private static readonly StringName BaseMap = "base_map";

    private static readonly StringName ClipLength = "clip_length";

    private static readonly Dictionary<string, Shader> Shaders = new Dictionary<string, Shader>();

    public static ShaderMaterial Create(DrawKey key, Texture2D texture, EffectMeshClip? clip = null,
        bool isDoubleSided = false)
    {
        var material = new ShaderMaterial
        {
            Shader = ResolveShader(key, clip?.MovesUv, isDoubleSided),
            RenderPriority = SelectRenderPriority(key)
        };

        material.SetShaderParameter(BaseMap, texture);

        if (clip != null)
        {
            material.SetShaderParameter(ModelShaderBuilder.BoneFrames, clip.BoneFrames);
            material.SetShaderParameter(ClipLength, clip.Length);
        }

        return material;
    }

    public static IEnumerable<Shader> ShaderList(DrawKey key)
    {
        yield return ResolveShader(key, clipMovesUv: null, isDoubleSided: false);

        if (key.IsBuiltInMesh || key.IsStrip)
        {
            yield break;
        }

        yield return ResolveShader(key, clipMovesUv: false, isDoubleSided: false);
        yield return ResolveShader(key, clipMovesUv: true, isDoubleSided: false);

        if (!key.Alpha)
        {
            yield break;
        }

        yield return ResolveShader(key, clipMovesUv: null, isDoubleSided: true);
        yield return ResolveShader(key, clipMovesUv: false, isDoubleSided: true);
        yield return ResolveShader(key, clipMovesUv: true, isDoubleSided: true);
    }

    private static int SelectRenderPriority(DrawKey key)
    {
        if (!key.DepthTest)
        {
            return OverlayPriority;
        }

        return key.Alpha && key.Blend is BlendClass.Additive or BlendClass.AdditiveColor or BlendClass.AdditiveInverse
            or BlendClass.Screen
            ? AddedPriority
            : BlendedPriority;
    }

    private static Shader ResolveShader(DrawKey key, bool? clipMovesUv, bool isDoubleSided)
    {
        var code = BuildCode(key, clipMovesUv, isDoubleSided);

        if (!Shaders.TryGetValue(code, out var shader))
        {
            shader = new Shader { Code = code };
            Shaders[code] = shader;
        }

        return shader;
    }

    private static string BuildCode(DrawKey key, bool? clipMovesUv, bool isDoubleSided)
    {
        var blend = SelectBlendVariant(key.Alpha ? key.Blend : BlendClass.Normal);
        var code = new StringBuilder("shader_type spatial;\n")
            .Append("render_mode ")
            .Append(blend.Mode)
            .Append(", unshaded, ")
            .Append(!key.IsBuiltInMesh && !key.IsStrip && key.Alpha && !isDoubleSided ? "cull_back" : "cull_disabled")
            .Append(", ")
            .Append(key.Alpha ? "depth_draw_never" : "depth_draw_opaque")
            .Append(key.DepthTest ? "" : ", depth_test_disabled")
            .Append(", fog_disabled;\n")
            .Append("uniform sampler2D base_map : ")
            .Append(SelectFilterHint(key.Filter))
            .Append(key.IsBuiltInMesh || key.IsStrip ? ", repeat_disable;\n" : ", repeat_enable;\n");

        code.Append(blend.Defines);

        if (!key.Alpha)
        {
            code.Append("#define EFFECT_OPAQUE\n");
        }

        if (key.Billboard)
        {
            code.Append("#define EFFECT_BILLBOARD\n");
        }

        if (key.IsShape)
        {
            code.Append("#define EFFECT_SHAPE\n");
        }

        if (key.IsStrip)
        {
            code.Append("#define EFFECT_STRIP\n");
        }

        if (clipMovesUv is { } movesUv)
        {
            code.Append(movesUv ? "#define EFFECT_UV_ANIMATED\n" : "#define EFFECT_ANIMATED\n");
        }

        return code.Append("#include \"").Append(BodyPath).Append("\"\n").ToString();
    }

    private static BlendVariant SelectBlendVariant(BlendClass blend)
    {
        return blend switch
        {
            BlendClass.Normal => new BlendVariant("blend_mix", ""),
            BlendClass.Additive => new BlendVariant("blend_premul_alpha", "#define EFFECT_ADDITIVE\n"),
            BlendClass.AdditiveColor => new BlendVariant("blend_premul_alpha",
                "#define EFFECT_ADDITIVE\n#define EFFECT_ADDITIVE_COLOR\n"),
            BlendClass.AdditiveInverse => new BlendVariant("blend_premul_alpha",
                "#define EFFECT_ADDITIVE\n#define EFFECT_ADDITIVE_INVERSE\n"),
            BlendClass.Premultiplied => new BlendVariant("blend_premul_alpha", ""),
            BlendClass.Screen => new BlendVariant("blend_premul_alpha", "#define EFFECT_SCREEN\n"),
            _ => throw new ArgumentOutOfRangeException(nameof(blend), blend, null)
        };
    }

    private static string SelectFilterHint(BaseMaterial3D.TextureFilterEnum filter)
    {
        return filter switch
        {
            BaseMaterial3D.TextureFilterEnum.Nearest => "filter_nearest",
            BaseMaterial3D.TextureFilterEnum.Linear => "filter_linear",
            BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps => "filter_nearest_mipmap",
            BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps => "filter_linear_mipmap",
            BaseMaterial3D.TextureFilterEnum.NearestWithMipmapsAnisotropic => "filter_nearest_mipmap_anisotropic",
            BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic => "filter_linear_mipmap_anisotropic",
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, null)
        };
    }

    private record BlendVariant(string Mode, string Defines);
}
