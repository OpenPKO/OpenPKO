using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public partial class ChangelogWindow : WindowFrame
{
    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public ScrollContainer VersionScroll { get; set; } = null!;

    [Export] public ChangelogVersionView VersionView { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    public void Setup(IReadOnlyList<ChangelogVersion> versions)
    {
        foreach (var version in versions)
        {
            var row = RowScene.Instantiate<ChangelogRow>();

            row.SetVersion(version);
            row.Pressed += () => SelectVersion(row, version);
            row.FocusEntered += () => SelectVersion(row, version);

            Rows.AddChild(row);
        }

        KeepFocusInRows();
    }

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
    }

    // The screens behind the window take the cancel key in _Input, so the window must take it there too.
    public override void _Input(InputEvent inputEvent)
    {
        if (IsVisibleInTree() && inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();

            Hide();
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        if (inputEvent.IsActionPressed(InputActionName.PageUp, allowEcho: true))
        {
            ScrollByPages(-1);
        }
        else if (inputEvent.IsActionPressed(InputActionName.PageDown, allowEcho: true))
        {
            ScrollByPages(1);
        }
        else if (inputEvent.IsActionPressed(InputActionName.Accept))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public void ShowNewestVersion()
    {
        Show();

        Rows.GetChildren().OfType<ChangelogRow>().FirstOrDefault()?.GrabFocus();
    }

    private void KeepFocusInRows()
    {
        var rows = Rows.GetChildren().OfType<ChangelogRow>().ToList();

        if (rows.Count == 0)
        {
            return;
        }

        rows[0].FocusNeighborTop = ".";
        rows[^1].FocusNeighborBottom = ".";
    }

    private void SelectVersion(ChangelogRow selected, ChangelogVersion version)
    {
        foreach (var row in Rows.GetChildren().OfType<ChangelogRow>())
        {
            row.SetPressedNoSignal(row == selected);
        }

        VersionView.SetVersion(version);
        VersionScroll.ScrollVertical = 0;
    }

    private void ScrollByPages(int pages)
    {
        VersionScroll.ScrollVertical += pages * (int)VersionScroll.Size.Y;

        GetViewport().SetInputAsHandled();
    }
}
