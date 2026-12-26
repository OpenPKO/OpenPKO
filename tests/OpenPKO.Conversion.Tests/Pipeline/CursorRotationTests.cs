using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Cursors;
using OpenPKO.Legacy.MindPower.Textures;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class CursorRotationTests
    {
        private const int Size = 32;

        private static readonly Rgba32 Ink = new Rgba32(40, 160, 255, 255);

        [Test]
        public void A_quarter_turn_puts_a_vertical_line_on_the_middle_row_with_the_hotspot_in_the_centre()
        {
            var rotated = CursorRotation.Rotate([CreateLine(0, 21)], 90).Single();

            Assert.That(FindOpaque(rotated), Is.EquivalentTo(Enumerable.Range(5, 22).Select(x => new Point(x, 16))));
            Assert.That(new Point(rotated.HotspotX, rotated.HotspotY), Is.EqualTo(new Point(16, 16)));
        }

        [Test]
        public void Frames_of_different_lengths_keep_their_common_centre()
        {
            var rotated = CursorRotation.Rotate([CreateLine(0, 21), CreateLine(3, 18)], 90);

            Assert.That(FindOpaque(rotated[1]), Is.EquivalentTo(Enumerable.Range(8, 16).Select(x => new Point(x, 16))));
        }

        [Test]
        public void A_turn_of_45_degrees_puts_the_line_from_the_top_left_to_the_bottom_right()
        {
            var opaque = FindOpaque(CursorRotation.Rotate([CreateLine(0, 21)], 45).Single());

            Assert.That(opaque, Has.Count.GreaterThanOrEqualTo(14));
            Assert.That(opaque, Has.All.Matches<Point>(point => System.Math.Abs(point.X - point.Y) <= 1));
        }

        [Test]
        public void A_turn_of_minus_45_degrees_puts_the_line_from_the_bottom_left_to_the_top_right()
        {
            var opaque = FindOpaque(CursorRotation.Rotate([CreateLine(0, 21)], -45).Single());

            Assert.That(opaque, Has.Count.GreaterThanOrEqualTo(14));
            Assert.That(opaque, Has.All.Matches<Point>(point => System.Math.Abs(point.X + point.Y - 31) <= 1));
        }

        private static CursorFrame CreateLine(int top, int bottom)
        {
            var pixels = new Rgba32[Size * Size];

            for (var y = top; y <= bottom; y++)
            {
                pixels[y * Size] = Ink;
            }

            return new CursorFrame(new RgbaImage(Size, Size, pixels), 0, 0);
        }

        private static List<Point> FindOpaque(CursorFrame frame)
        {
            var image = frame.Image;

            return Enumerable.Range(0, image.Width * image.Height)
                .Where(index => image.Pixels[index].A > 0)
                .Select(index => new Point(index % image.Width, index / image.Width))
                .ToList();
        }

        private record Point(int X, int Y);
    }
}
