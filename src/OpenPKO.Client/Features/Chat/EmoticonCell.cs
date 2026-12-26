using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Chat;

public partial class EmoticonCell : PressablePanel
{
    private Texture2D? _picture;

    public Texture2D? Picture
    {
        get => _picture;
        set
        {
            _picture = value;

            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        base._Draw();

        if (_picture is null)
        {
            return;
        }

        var box = FindStateBox();
        var area = new Rect2(box.GetOffset(), Size - box.GetMinimumSize());
        var scale = Mathf.Min(area.Size.X / _picture.GetWidth(), area.Size.Y / _picture.GetHeight());
        var pictureSize = _picture.GetSize() * scale;

        DrawTextureRect(_picture, new Rect2(area.Position + ((area.Size - pictureSize) / 2), pictureSize), tile: false);
    }
}
