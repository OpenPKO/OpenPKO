using Godot;

namespace Top.Client.Features.SceneEvents;

// TODO: Show the born effect of the scene event in place of the ring, once the client renders effects.
public partial class SceneEventMarker : Node3D
{
    [Export] public Label3D NameLabel { get; set; } = null!;

    [Export] public Node3D Ring { get; set; } = null!;

    public void Setup(Vector3 groundPoint, string name, bool showsRing)
    {
        Position = groundPoint;
        Ring.Visible = showsRing;
        NameLabel.Text = name;
        NameLabel.Visible = name.Length > 0;
    }
}
