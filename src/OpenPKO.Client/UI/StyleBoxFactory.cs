using Godot;

namespace OpenPKO.Client.UI;

public static class StyleBoxFactory
{
    public const int SquareCorner = 0;

    public const int CornerDetail = 20;

    public static StyleBoxEmpty CreateEmpty(int horizontalMargin = 0, int verticalMargin = 0)
    {
        return new StyleBoxEmpty
        {
            ContentMarginLeft = horizontalMargin,
            ContentMarginRight = horizontalMargin,
            ContentMarginTop = verticalMargin,
            ContentMarginBottom = verticalMargin
        };
    }

    public static StyleBoxFlat CreateFlat(
        Color background,
        int cornerRadius,
        int horizontalMargin = 0,
        int verticalMargin = 0)
    {
        var box = new StyleBoxFlat
        {
            BgColor = background,
            ContentMarginLeft = horizontalMargin,
            ContentMarginRight = horizontalMargin,
            ContentMarginTop = verticalMargin,
            ContentMarginBottom = verticalMargin
        };

        box.SetCornerRadiusAll(cornerRadius);

        return box;
    }

    public static StyleBoxFlat CreateTopDivider(Color divider, int dividerWidth, int topMargin)
    {
        var box = CreateFlat(Colors.Transparent, SquareCorner);

        box.DrawCenter = false;
        box.BorderColor = divider;
        box.BorderWidthTop = dividerWidth;
        box.ContentMarginTop = topMargin;

        return box;
    }

    public static StyleBoxFlat CreateBordered(
        Color background,
        Color border,
        int borderWidth,
        int cornerRadius,
        int horizontalMargin = 0,
        int verticalMargin = 0)
    {
        var box = CreateFlat(background, cornerRadius, horizontalMargin, verticalMargin);

        box.BorderColor = border;
        box.SetBorderWidthAll(borderWidth);

        return box;
    }
}
