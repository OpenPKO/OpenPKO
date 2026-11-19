using Godot;

namespace Top.Client.Features.Lobby.Create.Widgets;

public partial class CharacterArea : Button
{
    public void Cover(Rect2 box)
    {
        Position = box.Position;
        Size = box.Size;
    }
}
