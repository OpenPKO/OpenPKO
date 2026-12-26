using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.Craft;

public partial class CraftingDie : Control
{
    public const int FirstFace = 1;

    public const int LastFace = 6;

    private const float PipRadiusRatio = 0.09f;

    private const float PipInsetRatio = 0.27f;

    private static readonly IReadOnlyList<IReadOnlyList<Vector2>> FacePips =
    [
        [new(0, 0)],
        [new(-1, -1), new(1, 1)],
        [new(-1, -1), new(0, 0), new(1, 1)],
        [new(-1, -1), new(1, -1), new(-1, 1), new(1, 1)],
        [new(-1, -1), new(1, -1), new(0, 0), new(-1, 1), new(1, 1)],
        [new(-1, -1), new(1, -1), new(-1, 0), new(1, 0), new(-1, 1), new(1, 1)],
    ];

    public int Face { get; private set; } = FirstFace;

    public void SetFace(int face, bool isIdle)
    {
        Face = face;
        ThemeTypeVariation = isIdle ? CraftingGameStyle.IdleDie : CraftingGameStyle.Die;

        QueueRedraw();
    }

    public override void _Draw()
    {
        var bounds = new Rect2(Vector2.Zero, Size);
        var centre = Size / 2f;
        var side = Mathf.Min(Size.X, Size.Y);
        var color = GetThemeColor(CraftingGameStyle.PipColorName);

        DrawStyleBox(GetThemeStylebox(CraftingGameStyle.FaceStyleName), bounds);

        foreach (var pip in FacePips[Face - FirstFace])
        {
            DrawCircle(centre + (pip * side * PipInsetRatio), side * PipRadiusRatio, color, true, -1f, true);
        }
    }
}
