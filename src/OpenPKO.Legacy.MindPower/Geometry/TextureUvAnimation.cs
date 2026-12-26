using System.Numerics;

namespace OpenPKO.Legacy.MindPower.Geometry
{
    /// <summary>
    /// Per-stage texture-UV transform track.
    /// <br/> lwAnimDataTexUV (lwExpObj.h)
    /// </summary>
    public class TextureUvAnimation
    {
        public int Subset;
        public int Stage;
        public Matrix4x4[] Frames;
    }
}
