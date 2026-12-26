using OpenPKO.Legacy.MindPower.Textures;

namespace OpenPKO.Legacy.MindPower.Cursors
{
    public class CursorFrame(RgbaImage image, int hotspotX, int hotspotY)
    {
        public RgbaImage Image { get; } = image;

        public int HotspotX { get; } = hotspotX;

        public int HotspotY { get; } = hotspotY;
    }
}
