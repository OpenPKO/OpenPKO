using Godot;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public partial class CharacterDescriptionRow : PanelContainer
{
    private const float LowestShownPart = 0.15f;

    private const float HeadRoom = 0.06f;

    [Export] public Label PortraitNameLabel { get; set; } = null!;

    [Export] public Control ModelView { get; set; } = null!;

    [Export] public Node3D ModelStand { get; set; } = null!;

    [Export] public Camera3D ModelCamera { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label TextLabel { get; set; } = null!;

    [Export] public float ModelTurnDegrees { get; set; } = 20f;

    public bool ShowsModel => ModelView.Visible;

    public void SetCharacter(string startingCharacterName, string text)
    {
        PortraitNameLabel.Text = startingCharacterName;
        NameLabel.Text = startingCharacterName;
        TextLabel.Text = text;
    }

    public void ShowModel(Node3D model, float modelHeight)
    {
        ModelStand.AddChild(model);
        ModelStand.Rotation = new Vector3(0f, Mathf.DegToRad(ModelTurnDegrees), 0f);

        var bottom = modelHeight * LowestShownPart;
        var top = modelHeight * (1f + HeadRoom);
        var distance = (top - bottom) / 2f / Mathf.Tan(Mathf.DegToRad(ModelCamera.Fov) / 2f);

        ModelCamera.Position = new Vector3(0f, (top + bottom) / 2f, distance);
        ModelCamera.Rotation = Vector3.Zero;

        PortraitNameLabel.Hide();
        ModelView.Show();
    }
}
