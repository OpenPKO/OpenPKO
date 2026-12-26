using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Cursors;
using OpenPKO.Legacy.MindPower.Textures;

namespace OpenPKO.Conversion.Pipeline
{
    public static class CursorRotation
    {
        private const int ScalePasses = 3;

        private const int Scale = 1 << ScalePasses;

        public static IReadOnlyList<CursorFrame> Rotate(IReadOnlyList<CursorFrame> frames, int degrees)
        {
            var offset = FindCentringOffset(frames);

            return frames.Select(frame => Rotate(Shift(frame.Image, offset), degrees)).ToArray();
        }

        private static CursorFrame Rotate(RgbaImage image, int degrees)
        {
            var isQuarterTurn = degrees % 90 == 0;
            var source = isQuarterTurn ? image : ScaleUp(image);
            var scale = isQuarterTurn ? 1 : Scale;
            var radians = degrees * Math.PI / 180.0;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            var centreX = image.Width / 2.0;
            var centreY = image.Height / 2.0;
            var pixels = new Rgba32[image.Width * image.Height];

            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    var offsetX = x + 0.5 - centreX;
                    var offsetY = y + 0.5 - centreY;
                    var sourceX = (int)Math.Floor((centreX + (offsetX * cos) - (offsetY * sin)) * scale);
                    var sourceY = (int)Math.Floor((centreY + (offsetX * sin) + (offsetY * cos)) * scale);

                    if (sourceX >= 0 && sourceY >= 0 && sourceX < source.Width && sourceY < source.Height)
                    {
                        pixels[(y * image.Width) + x] = source.Pixels[(sourceY * source.Width) + sourceX];
                    }
                }
            }

            return new CursorFrame(new RgbaImage(image.Width, image.Height, pixels), image.Width / 2,
                image.Height / 2);
        }

        private static Offset FindCentringOffset(IReadOnlyList<CursorFrame> frames)
        {
            var image = frames[0].Image;
            var opaque = frames
                .SelectMany(frame => Enumerable.Range(0, frame.Image.Pixels.Length)
                    .Where(index => frame.Image.Pixels[index].A > 0))
                .Select(index => new Offset(index % image.Width, index / image.Width))
                .ToArray();

            if (opaque.Length == 0)
            {
                return new Offset(0, 0);
            }

            var left = opaque.Min(point => point.X);
            var top = opaque.Min(point => point.Y);
            var width = opaque.Max(point => point.X) - left + 1;
            var height = opaque.Max(point => point.Y) - top + 1;

            return new Offset(((image.Width - width) / 2) - left, ((image.Height - height) / 2) - top);
        }

        private static RgbaImage Shift(RgbaImage image, Offset offset)
        {
            var pixels = new Rgba32[image.Pixels.Length];

            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    var targetX = x + offset.X;
                    var targetY = y + offset.Y;

                    if (targetX >= 0 && targetY >= 0 && targetX < image.Width && targetY < image.Height)
                    {
                        pixels[(targetY * image.Width) + targetX] = image.Pixels[(y * image.Width) + x];
                    }
                }
            }

            return new RgbaImage(image.Width, image.Height, pixels);
        }

        private static RgbaImage ScaleUp(RgbaImage image)
        {
            for (var pass = 0; pass < ScalePasses; pass++)
            {
                image = Scale2X(image);
            }

            return image;
        }

        private static RgbaImage Scale2X(RgbaImage image)
        {
            var width = image.Width;
            var height = image.Height;
            var pixels = new Rgba32[width * height * 4];

            Rgba32 At(int x, int y)
            {
                return image.Pixels[(Math.Clamp(y, 0, height - 1) * width) + Math.Clamp(x, 0, width - 1)];
            }

            void Put(int x, int y, Rgba32 pixel)
            {
                pixels[(y * width * 2) + x] = pixel;
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var middle = At(x, y);
                    var above = At(x, y - 1);
                    var right = At(x + 1, y);
                    var left = At(x - 1, y);
                    var below = At(x, y + 1);

                    Put(2 * x, 2 * y,
                        left.Equals(above) && !left.Equals(below) && !above.Equals(right) ? above : middle);
                    Put((2 * x) + 1, 2 * y,
                        above.Equals(right) && !above.Equals(left) && !right.Equals(below) ? right : middle);
                    Put(2 * x, (2 * y) + 1,
                        below.Equals(left) && !below.Equals(right) && !left.Equals(above) ? left : middle);
                    Put((2 * x) + 1, (2 * y) + 1,
                        right.Equals(below) && !right.Equals(above) && !below.Equals(left) ? below : middle);
                }
            }

            return new RgbaImage(width * 2, height * 2, pixels);
        }

        private record Offset(int X, int Y);
    }
}
