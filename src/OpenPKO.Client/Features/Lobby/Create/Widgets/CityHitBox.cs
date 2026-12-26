using Godot;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public partial class CityHitBox : Button
{
    private const float ShapeAlpha = 0.5f;

    private Bitmap? _shape;

    public void ShowShape(Texture2D piece)
    {
        _shape = new Bitmap();
        _shape.CreateFromImageAlpha(piece.GetImage(), ShapeAlpha);
    }

    public override bool _HasPoint(Vector2 point)
    {
        if (!new Rect2(Vector2.Zero, Size).HasPoint(point))
        {
            return false;
        }

        if (_shape == null)
        {
            return true;
        }

        var shapeSize = _shape.GetSize();
        var pixel = (Vector2I)(point / Size * shapeSize);

        return _shape.GetBitv(pixel.Clamp(Vector2I.Zero, shapeSize - Vector2I.One));
    }
}
