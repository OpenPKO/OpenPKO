using Godot;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public partial class ChangelogSectionView : VBoxContainer
{
    [Export] public Label Header { get; set; } = null!;

    [Export] public Container Entries { get; set; } = null!;

    [Export] public PackedScene EntryScene { get; set; } = null!;

    public void SetSection(ChangelogSection section)
    {
        Header.Text = section.Title;

        foreach (var entry in section.Entries)
        {
            var label = EntryScene.Instantiate<ChangelogEntryLabel>();

            Entries.AddChild(label);
            label.SetEntry(entry);
        }
    }
}
