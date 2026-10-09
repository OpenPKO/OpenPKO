using Godot;

namespace Top.Client.UI;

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
}
