using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public partial class CharacterArea : PressablePanel
{
    public void Cover(Rect2 box)
    {
        Position = box.Position;
        Size = box.Size;
    }
}
