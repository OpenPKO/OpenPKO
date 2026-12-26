using System.Numerics;

namespace OpenPKO.Legacy.Tables.Records
{
    public class MapInfoRecord : TableRecord
    {
        public string DisplayName;
        public bool ShowSwitch;
        public int InitX;
        public int InitY;
        public Vector3 LightDirection = new Vector3(1f, 1f, -1f);
        public int[] LightColor = { 255, 255, 255 };
    }
}
