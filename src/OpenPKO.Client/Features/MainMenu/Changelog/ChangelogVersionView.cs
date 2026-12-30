using Godot;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public partial class ChangelogVersionView : VBoxContainer
{
    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Container Sections { get; set; } = null!;

    [Export] public PackedScene SectionScene { get; set; } = null!;

    public void SetVersion(ChangelogVersion version)
    {
        NameLabel.Text = version.Name;

        foreach (var child in Sections.GetChildren())
        {
            Sections.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var section in version.Sections)
        {
            var view = SectionScene.Instantiate<ChangelogSectionView>();

            Sections.AddChild(view);
            view.SetSection(section);
        }
    }
}
