using System.ComponentModel;
using Newtonsoft.Json;
using OpenPKO.Contracts.Assets.Models.Materials;

namespace OpenPKO.Contracts.Assets.Models.Extras
{
    public class RenderStateExtras
    {
        [JsonProperty("srcBlend")] [DefaultValue(BlendFactor.One)]
        public BlendFactor SrcBlend = BlendFactor.One;

        [JsonProperty("dstBlend")] [DefaultValue(BlendFactor.Zero)]
        public BlendFactor DstBlend = BlendFactor.Zero;

        [JsonProperty("blendEnabled")] [DefaultValue(false)]
        public bool BlendEnabled;

        [JsonProperty("zWrite")] [DefaultValue(true)]
        public bool ZWrite = true;

        [JsonProperty("cull")] public FaceCulling? Cull;

        [JsonProperty("alphaTestCutoff")] public float? AlphaTestCutoff;

        [JsonProperty("lit")] [DefaultValue(true)]
        public bool Lit = true;

        [JsonProperty("transparency")] [DefaultValue(TransparencyMode.Filter)]
        public TransparencyMode Transparency = TransparencyMode.Filter;
    }
}
