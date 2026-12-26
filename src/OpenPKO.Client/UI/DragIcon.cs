using Godot;

namespace OpenPKO.Client.UI;

public partial class DragIcon : Control
{
    private const float Alpha = 0.85f;

    public DragIcon(TextureRect icon)
    {
        AddChild(new TextureRect
        {
            Texture = icon.Texture,
            Size = icon.Size,
            Position = -icon.Size / 2f,
            ExpandMode = icon.ExpandMode,
            StretchMode = icon.StretchMode,
            TextureFilter = icon.TextureFilter,
            Modulate = new Color(Colors.White, Alpha),
        });
    }
}
