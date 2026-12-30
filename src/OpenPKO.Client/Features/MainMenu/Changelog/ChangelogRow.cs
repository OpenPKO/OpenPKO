using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public partial class ChangelogRow : PressablePanel
{
    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label ReleaseDateLabel { get; set; } = null!;

    public void SetVersion(ChangelogVersion version)
    {
        NameLabel.Text = version.Name;
        ReleaseDateLabel.Text = version.ReleaseDate;
    }
}
