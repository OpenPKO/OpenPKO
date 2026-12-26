using System.Numerics;

namespace OpenPKO.Legacy.MindPower.Geometry
{
    /// <summary>
    /// Per-frame transform track.
    /// <br/> lwAnimDataMatrix (lwExpObj.h)
    /// </summary>
    public class MatrixAnimation
    {
        public Matrix4x4[] Frames;
    }
}
