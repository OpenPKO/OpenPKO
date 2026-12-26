using Godot;
using Top.Client.UI;

namespace Top.Client.Features.Lobby.Create.Widgets;

public partial class CharacterArea : PressablePanel
{
    public void Cover(Rect2 box)
    {
        Position = box.Position;
        Size = box.Size;
    }
}
