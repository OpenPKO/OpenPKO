using System.Collections.Generic;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Legacy.MindPower.Geometry;

namespace OpenPKO.Conversion.Effects
{
    /// <summary>
    /// The blend class of each source and destination blend pair that the original effects use. The original back
    /// buffer had no alpha channel, so a destination alpha factor is one. A pair with no exact class has the
    /// nearest one.
    /// </summary>
    public static class BlendClassTable
    {
        private static readonly Dictionary<BlendPair, BlendClass> Exact = new Dictionary<BlendPair, BlendClass>
        {
            [new BlendPair(D3DBlend.SrcAlpha, D3DBlend.InvSrcAlpha)] = BlendClass.Normal,
            [new BlendPair(D3DBlend.SrcAlpha, D3DBlend.One)] = BlendClass.Additive,
            [new BlendPair(D3DBlend.SrcAlpha, D3DBlend.DestAlpha)] = BlendClass.Additive,
            [new BlendPair(D3DBlend.SrcColor, D3DBlend.One)] = BlendClass.AdditiveColor,
            [new BlendPair(D3DBlend.SrcColor, D3DBlend.DestAlpha)] = BlendClass.AdditiveColor,
            [new BlendPair(D3DBlend.InvSrcAlpha, D3DBlend.DestAlpha)] = BlendClass.AdditiveInverse,
            [new BlendPair(D3DBlend.InvSrcAlpha, D3DBlend.One)] = BlendClass.AdditiveInverse,
            [new BlendPair(D3DBlend.DestAlpha, D3DBlend.InvSrcAlpha)] = BlendClass.Premultiplied,
            [new BlendPair(D3DBlend.DestAlpha, D3DBlend.InvSrcColor)] = BlendClass.Screen,
            [new BlendPair(D3DBlend.InvDestColor, D3DBlend.One)] = BlendClass.Screen,
            [new BlendPair(D3DBlend.InvDestColor, D3DBlend.DestAlpha)] = BlendClass.Screen,
        };

        private static readonly Dictionary<BlendPair, BlendClass> Nearest = new Dictionary<BlendPair, BlendClass>
        {
            [new BlendPair(D3DBlend.One, D3DBlend.One)] = BlendClass.Additive,
            [new BlendPair(D3DBlend.One, D3DBlend.DestAlpha)] = BlendClass.Additive,
            [new BlendPair(D3DBlend.DestAlpha, D3DBlend.DestAlpha)] = BlendClass.Additive,
            [new BlendPair(D3DBlend.SrcColor, D3DBlend.InvSrcColor)] = BlendClass.Screen,
            [new BlendPair(D3DBlend.SrcAlpha, D3DBlend.InvSrcColor)] = BlendClass.Screen,
            [new BlendPair(D3DBlend.SrcColor, D3DBlend.InvSrcAlpha)] = BlendClass.Premultiplied,
            [new BlendPair(D3DBlend.SrcAlpha, D3DBlend.Zero)] = BlendClass.Normal,
            [new BlendPair(D3DBlend.InvSrcColor, D3DBlend.InvSrcAlpha)] = BlendClass.Normal,
        };

        public static BlendMatch Find(int source, int destination)
        {
            var pair = new BlendPair((D3DBlend)source, (D3DBlend)destination);

            if (Exact.TryGetValue(pair, out var exact))
            {
                return new BlendMatch(exact, IsExact: true);
            }

            return Nearest.TryGetValue(pair, out var nearest) ? new BlendMatch(nearest, IsExact: false) : null;
        }

        public record BlendMatch(BlendClass Blend, bool IsExact);

        private record BlendPair(D3DBlend Source, D3DBlend Destination);
    }
}
