using System.Linq;
using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class SliderStyle
{
    private const int TrackHeight = Spacing.Space4;

    private const int ThumbRadius = Spacing.Space8;

    private const int RingInnerRadius = ThumbRadius + Spacing.Space2;

    private const int TexturePadding = 1;

    private const float EdgeHalfWidth = 0.5f;

    private const int TickWidth = Spacing.Space2;

    private const int TickHeight = Spacing.Space4;

    private const int TickOffset = Spacing.Space2;

    private static readonly float[] DiscRadii = [0f, ThumbRadius - EdgeHalfWidth, ThumbRadius + EdgeHalfWidth];

    private static readonly float[] DiscOpacities = [1f, 1f, 0f];

    private static readonly float[] RingOpacities = [0f, 1f, 1f, 0f];

    private static readonly Vector2 ThumbCentre = new(0.5f, 0.5f);

    private static readonly Vector2 ThumbEdge = new(1f, 0.5f);

    private static readonly StringName SliderType = "HSlider";

    public static void Build(Theme theme, ThemeContext context)
    {
        var fill = CreateTrackBox(context.Get(ThemeRegistry.SliderFill));
        var thumb = context.Get(ThemeRegistry.SliderThumb);
        var ringOuterRadius = RingInnerRadius + context.Get(ThemeRegistry.FocusRingWidth);
        var thumbSize = 2 * (ringOuterRadius + TexturePadding);

        theme.SetStylebox("slider", SliderType, CreateTrackBox(context.Get(ThemeRegistry.SliderTrack)));
        theme.SetStylebox("grabber_area", SliderType, fill);
        theme.SetStylebox("grabber_area_highlight", SliderType, fill);

        theme.SetIcon("grabber", SliderType, CreateThumb(thumb, thumbSize));
        theme.SetIcon("grabber_highlight", SliderType,
            CreateRingedThumb(thumb, context.Get(ThemeRegistry.FocusRing), ringOuterRadius, thumbSize));
        theme.SetIcon("grabber_disabled", SliderType,
            CreateThumb(context.Get(ThemeRegistry.SliderThumbDisabled), thumbSize));

        theme.SetIcon("tick", SliderType, CreateTick(context.Get(ThemeRegistry.SliderTick)));
        theme.SetConstant("tick_offset", SliderType, TickOffset);
    }

    private static StyleBoxFlat CreateTrackBox(Color color)
    {
        return StyleBoxFactory.CreateFlat(color, TrackHeight / 2, verticalMargin: TrackHeight / 2);
    }

    private static GradientTexture2D CreateThumb(Color thumb, int size)
    {
        return CreateThumbTexture(size, DiscRadii, GradientFactory.Fade(thumb, DiscOpacities));
    }

    private static GradientTexture2D CreateRingedThumb(Color thumb, Color ring, int ringOuterRadius, int size)
    {
        float[] radii =
        [
            .. DiscRadii,
            RingInnerRadius - EdgeHalfWidth, RingInnerRadius + EdgeHalfWidth,
            ringOuterRadius - EdgeHalfWidth, ringOuterRadius + EdgeHalfWidth
        ];

        return CreateThumbTexture(size, radii,
            [.. GradientFactory.Fade(thumb, DiscOpacities), .. GradientFactory.Fade(ring, RingOpacities)]);
    }

    private static GradientTexture2D CreateThumbTexture(int size, float[] radii, Color[] colors)
    {
        var pixelsToEdge = (size - 1) / 2f;

        return GradientFactory.CreateRadialTexture([.. radii.Select(radius => radius / pixelsToEdge)], colors, size,
            ThumbCentre, ThumbEdge);
    }

    private static ImageTexture CreateTick(Color color)
    {
        var image = Image.CreateEmpty(TickWidth, TickHeight, false, Image.Format.Rgba8);

        image.Fill(color);

        return ImageTexture.CreateFromImage(image);
    }
}
