using System.Collections.Generic;
using System.Text;
using Godot;
using Top.Contracts.Assets.Models.Materials;
using Top.Logging;

namespace Top.Client.Rendering.Models.Materials;

public static class ModelShaderBuilder
{
    private const string BodyPath = "res://Rendering/Assets/Model.gdshaderinc";

    private static readonly Dictionary<string, Shader> Variants = new Dictionary<string, Shader>();

    private static readonly Dictionary<Shader, ShaderVariant> States = new Dictionary<Shader, ShaderVariant>();

    public static ShaderMaterial CreateMaterial(RenderState state, Texture2D? texture, Skinning skinning)
    {
        var material = new ShaderMaterial { Shader = ResolveShader(state, skinning) };

        material.SetShaderParameter("base_map", texture is null ? default : (Variant)texture);
        material.SetShaderParameter("alpha_cutoff", state.Cutoff);
        material.SetShaderParameter("opacity", state.Opacity);

        return material;
    }

    public static Shader ResolveShader(RenderState state, Skinning skinning)
    {
        return ResolveShader(state, skinning, isScrolled: false);
    }

    private static Shader ResolveShader(RenderState state, Skinning skinning, bool isScrolled)
    {
        var code = BuildCode(state, skinning, isScrolled);

        lock (Variants)
        {
            if (Variants.TryGetValue(code, out var known))
            {
                return known;
            }

            var shader = new Shader { Code = code };

            Variants[code] = shader;
            States[shader] = new ShaderVariant(state, skinning, isScrolled);

            return shader;
        }
    }

    public static Shader? ResolveShader(Shader variant, Skinning skinning)
    {
        return FindVariant(variant) is { } known ? ResolveShader(known.State, skinning, known.IsScrolled) : null;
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

        return ResolveShader(light, known.Skinning, isScrolled: true);
    }

    private static ShaderVariant? FindVariant(Shader variant)
    {
        lock (Variants)
        {
            return States.TryGetValue(variant, out var known) ? known : null;
        }
    }

    private static string BuildCode(RenderState state, Skinning skinning, bool isScrolled)
    {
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

        if (isScrolled)
        {
            defines.Add("TOP_UV_SCROLL");
        }

        switch (skinning)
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
            modes.Add("blend_add");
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

    private record ShaderVariant(RenderState State, Skinning Skinning, bool IsScrolled);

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
