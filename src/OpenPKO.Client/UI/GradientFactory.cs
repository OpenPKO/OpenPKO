using Godot;

namespace OpenPKO.Client.UI;

public static class GradientFactory
{
    public static Color[] Fade(Color color, float[] opacities)
    {
        var colors = new Color[opacities.Length];

        for (var index = 0; index < opacities.Length; index++)
        {
            colors[index] = new Color(color, color.A * opacities[index]);
        }

        return colors;
    }

    public static GradientTexture2D CreateRadialTexture(float[] offsets, Color[] colors, int size, Vector2 from,
        Vector2 to)
    {
        return new GradientTexture2D
        {
            Gradient = new Gradient { Offsets = offsets, Colors = colors },
            Width = size,
            Height = size,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = from,
            FillTo = to
        };
    }
}
