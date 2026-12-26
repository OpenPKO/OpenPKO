using System.Globalization;
using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Maps.Views;

public partial class NpcListRow : PressablePanel
{
    private static readonly Vector2 MarkerCentre = new Vector2(8f, 8f);

    private static readonly StringName FontColorName = "font_color";

    [Export] public MapMarkerLayer Marker { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label DetailLabel { get; set; } = null!;

    [Export] public Label CoordinatesLabel { get; set; } = null!;

    public MapListRow Row { get; private set; }

    public void ShowNpc(MapListRow row)
    {
        Marker.Show();
        Marker.SetMarkers([new MapMarker(MapMarkerKind.GenericNpc, MarkerCentre)]);
        LevelLabel.Hide();
        ShowRow(row);
    }

    public void ShowMonster(MapListRow row, string level, StringName levelColorName)
    {
        Marker.Hide();
        LevelLabel.Text = level;
        LevelLabel.AddThemeColorOverride(FontColorName, LevelLabel.GetThemeColor(levelColorName));
        LevelLabel.Show();
        ShowRow(row);
    }

    private void ShowRow(MapListRow row)
    {
        Row = row;
        TitleLabel.Text = row.Title;
        DetailLabel.Text = row.Detail;
        DetailLabel.Visible = row.Detail.Length > 0;
        CoordinatesLabel.Text = string.Create(CultureInfo.InvariantCulture,
            $"{Mathf.RoundToInt(row.Position.X)}, {Mathf.RoundToInt(row.Position.Y)}");
    }
}
