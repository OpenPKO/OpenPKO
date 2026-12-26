using System.Numerics;

namespace OpenPKO.Legacy.Tables.Records
{
    public class AreaRecord : TableRecord
    {
        public int[] Color;
        public int Music;
        public int[] EnvColor;
        public int[] LightColor;
        public Vector3 LightDir;
        public bool IsCity;
    }
}
