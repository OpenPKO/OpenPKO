using System.Collections.Generic;

namespace OpenPKO.Contracts.Assets.Effects
{
    public static class BuiltInMesh
    {
        public const string Triangle = "Triangle";

        public const string TrianglePlane = "TrianglePlane";

        public const string Rect = "Rect";

        public const string RectZ = "RectZ";

        public const string RectPlane = "RectPlane";

        public const string Cone = "Cone";

        public const string Cylinder = "Cylinder";

        public static readonly IReadOnlyList<string> All =
            [Triangle, TrianglePlane, Rect, RectZ, RectPlane, Cone, Cylinder];

        public static readonly IReadOnlyList<string> Shapes = [Cone, Cylinder];
    }
}
