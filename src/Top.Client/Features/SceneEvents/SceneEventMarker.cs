using Godot;

namespace Top.Client.Features.SceneEvents;

// TODO: Show the born effect of the scene event in place of the ring, once the client renders effects.
public partial class SceneEventMarker : Node3D
{
    [Export] public Label3D NameLabel { get; set; } = null!;

    public void Setup(Vector3 groundPoint, string name)
    {
        Position = groundPoint;
        NameLabel.Text = name;
        NameLabel.Visible = name.Length > 0;
    }
}
