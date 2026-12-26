using System.Collections.Generic;

namespace OpenPKO.Client.UI;

public static class Spacing
{
    public const int Space2 = 2;

    public const int Space4 = 4;

    public const int Space8 = 8;

    public const int Space12 = 12;

    public const int Space16 = 16;

    public const int Space20 = 20;

    public const int Space24 = 24;

    public const int Space36 = 36;

    public const int Space44 = 44;

    public const int Space56 = 56;

    public static readonly IReadOnlyList<int> Steps =
    [
        Space2, Space4, Space8, Space12, Space16, Space20, Space24, Space36, Space44, Space56
    ];
}
