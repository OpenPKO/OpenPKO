using System;
using System.Collections.Generic;
using System.Numerics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace OpenPKO.Conversion.Pipeline.Maps
{
    public class MapImageTexture
    {
        private readonly List<MipLevel> _levels = new List<MipLevel>();

        private MapImageTexture()
        {
        }

        public int Width => _levels[0].Width;

        public int Height => _levels[0].Height;

        public static MapImageTexture Load(string path, int size = 0)
        {
            using var image = Image.Load<Rgba32>(path);
            var texture = new MapImageTexture();

            if (size > 0)
            {
                image.Mutate(context => context.Resize(size, size, KnownResamplers.Box));
            }

            texture._levels.Add(MipLevel.Read(image));

            while (image.Width > 1 && image.Height > 1)
            {
                image.Mutate(context => context.Resize(image.Width / 2, image.Height / 2, KnownResamplers.Box));
                texture._levels.Add(MipLevel.Read(image));
            }

            return texture;
        }

        public Vector4 Sample(Vector2 uv, int level = 0)
        {
            return _levels[Math.Min(level, _levels.Count - 1)].Sample(uv);
        }

        private class MipLevel
        {
            private Vector4[] _texels;

            public int Width { get; private init; }

            public int Height { get; private init; }

            public static MipLevel Read(Image<Rgba32> image)
            {
                var level = new MipLevel
                {
                    Width = image.Width, Height = image.Height, _texels = new Vector4[image.Width * image.Height],
                };

                for (var y = 0; y < image.Height; y++)
                {
                    for (var x = 0; x < image.Width; x++)
                    {
                        level._texels[(y * image.Width) + x] = image[x, y].ToVector4();
                    }
                }

                return level;
            }

            public Vector4 Sample(Vector2 uv)
            {
                var x = ((uv.X - MathF.Floor(uv.X)) * Width) - 0.5f;
                var y = ((uv.Y - MathF.Floor(uv.Y)) * Height) - 0.5f;
                var x0 = (int)MathF.Floor(x);
                var y0 = (int)MathF.Floor(y);
                var fx = x - x0;
                var fy = y - y0;

                return Vector4.Lerp(
                    Vector4.Lerp(TexelAt(x0, y0), TexelAt(x0 + 1, y0), fx),
                    Vector4.Lerp(TexelAt(x0, y0 + 1), TexelAt(x0 + 1, y0 + 1), fx),
                    fy);
            }

            private Vector4 TexelAt(int x, int y)
            {
                return _texels[(((y % Height) + Height) % Height * Width) + (((x % Width) + Width) % Width)];
            }
        }
    }
}
