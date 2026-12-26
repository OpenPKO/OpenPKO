using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Textures;

namespace OpenPKO.Conversion.Textures
{
    public static class ColorKeyFilter
    {
        public static void Apply(RgbaImage image, Rgba32 key)
        {
            for (var i = 0; i < image.Pixels.Length; i++)
            {
                var p = image.Pixels[i];

                if (p.R == key.R && p.G == key.G && p.B == key.B)
                {
                    image.Pixels[i] = new Rgba32(0, 0, 0, 0);
                }
            }
        }
    }
}
