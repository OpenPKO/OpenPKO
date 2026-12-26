using System.Collections.Generic;
using System.Text;
using Godot;
using Newtonsoft.Json;
using OpenPKO.Contracts.Assets.Models.Materials;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Models.Materials;

public static class ModelShaderBuilder
{
    private const string BaseMapParameter = "base_map";

    private const string AlphaCutoffParameter = "alpha_cutoff";

    private const string OpacityParameter = "opacity";

    private const string BoneFramesParameter = "bone_frames";

    private const string BodyPath = "res://Rendering/Assets/Model.gdshaderinc";

    private const string VariantMeta = "top_shader_variant";

    public static readonly IReadOnlyList<string> MaterialParameters =
        [BaseMapParameter, AlphaCutoffParameter, OpacityParameter, BoneFramesParameter];

    public static readonly StringName BoneFrames = BoneFramesParameter;

    private static readonly Dictionary<string, Shader> Variants = new Dictionary<string, Shader>();

    private static readonly Dictionary<Shader, ShaderVariant> States = new Dictionary<Shader, ShaderVariant>();

    public static ShaderMaterial CreateMaterial(RenderState state, Texture2D? texture, Skinning skinning)
    {
        var material = new ShaderMaterial { Shader = ResolveShader(state, skinning) };

        material.SetShaderParameter(BaseMapParameter, texture is null ? default : (Variant)texture);
        material.SetShaderParameter(AlphaCutoffParameter, state.Cutoff);
        material.SetShaderParameter(OpacityParameter, state.Opacity);

        return material;
    }

    public static Shader ResolveShader(RenderState state, Skinning skinning)
    {
        return ResolveShader(new ShaderVariant(state, skinning, IsScrolled: false));
    }

    private static Shader ResolveShader(ShaderVariant variant)
    {
        var code = BuildCode(variant);

        lock (Variants)
        {
            if (Variants.TryGetValue(code, out var known))
            {
                return known;
            }

            var shader = new Shader { Code = code };

            Variants[code] = shader;
            States[shader] = variant;

            return shader;
        }
    }

    public static Shader? ResolveShader(Shader variant, Skinning skinning)
    {
        return FindVariant(variant) is { } known ? ResolveShader(known with { Skinning = skinning }) : null;
    }

    public static Shader? ResolveHighlightShader(Shader variant)
    {
        return FindVariant(variant) is { } known ? ResolveShader(known with { IsHighlighted = true }) : null;
    }

    public static Shader? ResolveLightShader(Shader variant)
    {
        if (FindVariant(variant) is not { } known)
        {
            return null;
        }

        var state = known.State;
        var light = new RenderState
        {
            TextureFile = state.TextureFile,
            SrcBlend = BlendFactor.One,
            DstBlend = BlendFactor.One,
            BlendEnabled = true,
            ZWrite = state.ZWrite,
            Cull = state.Cull,
            AlphaTest = state.AlphaTest,
            Cutoff = state.Cutoff,
            Lit = state.Lit,
            UvAnimated = true,
            Transparency = TransparencyMode.Additive,
        };

        return ResolveShader(known with { State = light, IsScrolled = true });
    }

    public static bool DescribeVariant(Shader variant, Resource target)
    {
        if (FindVariant(variant) is not { } known)
        {
            return false;
        }

        target.SetMeta(VariantMeta, JsonConvert.SerializeObject(known));

        return true;
    }

    public static bool IsBlended(Shader variant)
    {
        return FindVariant(variant) is { State.Blended: true };
    }

    public static bool IsDoubleSided(Shader variant)
    {
        return FindVariant(variant) is { State.Cull: FaceCulling.None };
    }

    public static bool IsAdditive(Shader variant)
    {
        return FindVariant(variant) is { State: { Blended: true } state }
               && state.EffectiveDstBlend == BlendFactor.One;
    }

    private static ShaderVariant? FindVariant(Shader variant)
    {
        lock (Variants)
        {
            if (States.TryGetValue(variant, out var known))
            {
                return known;
            }

            if (!variant.HasMeta(VariantMeta)
                || JsonConvert.DeserializeObject<ShaderVariant>(variant.GetMeta(VariantMeta).AsString()) is not { } described)
            {
                return null;
            }

            Variants.TryAdd(variant.Code, variant);
            States[variant] = described;

            return described;
        }
    }

    private static string BuildCode(ShaderVariant variant)
    {
        var state = variant.State;
        var modes = new List<string> { SelectCullMode(state.Cull) };
        var defines = new List<string>();

        if (state.Blended)
        {
            AppendBlendMode(state, modes, defines);

            if (state.Lit)
            {
                modes.Add("shadows_disabled");
            }

            if (CastsShadow(state))
            {
                modes.Add("depth_prepass_alpha");
            }
        }
        else
        {
            defines.Add("TOP_OPAQUE");
        }

        modes.Add(state.EffectiveZWrite ? "depth_draw_always" : "depth_draw_never");

        if (state.Lit)
        {
            modes.Add("ambient_light_disabled");
            modes.Add("specular_disabled");
        }
        else
        {
            modes.Add("unshaded");
            defines.Add("TOP_UNLIT");
        }

        if (state.AlphaTest)
        {
            defines.Add("TOP_ALPHA_TEST");
        }

        if (state.UvAnimated)
        {
            defines.Add("TOP_UV_ANIMATED");
        }

        if (variant.IsScrolled)
        {
            defines.Add("TOP_UV_SCROLL");
        }

        if (variant.IsHighlighted)
        {
            defines.Add("TOP_HIGHLIGHT");
        }

        switch (variant.Skinning)
        {
            case Skinning.Skinned:
                defines.Add("TOP_SKINNED");

                break;
            case Skinning.Rigid:
                defines.Add("TOP_RIGID");

                break;
            case Skinning.Looped:
                defines.Add("TOP_LOOPED");

                break;
        }

        var code = new StringBuilder("shader_type spatial;\n")
            .Append("render_mode ")
            .Append(string.Join(", ", modes))
            .Append(";\n");

        foreach (var define in defines)
        {
            code.Append("#define ").Append(define).Append('\n');
        }

        return code.Append("#include \"").Append(BodyPath).Append("\"\n").ToString();
    }

    private static bool CastsShadow(RenderState state)
    {
        return state.Lit
               && state.EffectiveZWrite
               && state.EffectiveSrcBlend == BlendFactor.SrcAlpha
               && state.EffectiveDstBlend == BlendFactor.OneMinusSrcAlpha;
    }

    private static void AppendBlendMode(RenderState state, List<string> modes, List<string> defines)
    {
        var source = state.EffectiveSrcBlend;
        var destination = state.EffectiveDstBlend;

        switch (source, destination)
        {
            case (BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcAlpha):
                modes.Add("blend_mix");

                return;
            case (BlendFactor.One, BlendFactor.OneMinusSrcAlpha):
                modes.Add("blend_premul_alpha");

                return;
            case (BlendFactor.DstColor, BlendFactor.Zero):
            case (BlendFactor.Zero, BlendFactor.SrcColor):
                modes.Add("blend_mul");

                return;
            case (BlendFactor.One, BlendFactor.Zero):
                modes.Add("blend_mix");
                defines.Add("TOP_SRC_ONE");

                return;
        }

        if (destination != BlendFactor.One)
        {
            modes.Add("blend_mix");
        }
        else
        {
            modes.Add("blend_premul_alpha");
            defines.Add("TOP_SRGB_ADD");

            switch (source)
            {
                case BlendFactor.SrcAlpha:
                    return;
                case BlendFactor.One:
                    defines.Add("TOP_SRC_ONE");

                    return;
                case BlendFactor.SrcColor:
                    defines.Add("TOP_SRC_COLOR");

                    return;
            }
        }

        Log.Warning($"blend {source}/{destination} has no Godot render mode");
    }

    private record ShaderVariant(RenderState State, Skinning Skinning, bool IsScrolled, bool IsHighlighted = false);

    private static string SelectCullMode(FaceCulling cull)
    {
        return cull switch
        {
            FaceCulling.None => "cull_disabled",
            FaceCulling.Front => "cull_front",
            _ => "cull_back"
        };
    }
}
