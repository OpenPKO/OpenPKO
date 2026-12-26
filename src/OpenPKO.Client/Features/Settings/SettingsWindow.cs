using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Settings;

public partial class SettingsWindow : WindowFrame
{
    private Control? _openPage;

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container Tabs { get; set; } = null!;

    [Export] public Container Pages { get; set; } = null!;

    [Export] public Button ResetButton { get; set; } = null!;

    [Export] public GameTab GameTab { get; set; } = null!;

    [Export] public InterfaceTab InterfaceTab { get; set; } = null!;

    [Export] public DisplayTab DisplayTab { get; set; } = null!;

    [Export] public GraphicsTab GraphicsTab { get; set; } = null!;

    [Export] public AudioTab AudioTab { get; set; } = null!;

    public void Setup(ClientSettings settings, MainWindow mainWindow, ActiveTheme activeTheme,
        Localizer localizer)
    {
        GameTab.Setup(settings);
        InterfaceTab.Setup(settings, mainWindow, activeTheme, localizer);
        DisplayTab.Setup(settings, mainWindow, localizer);
        GraphicsTab.Setup(settings, localizer);
        AudioTab.Setup(settings);
    }

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
        ResetButton.Pressed += ResetOpenTab;
        VisibilityChanged += RestoreWindowModeWhenClosed;

        var tabs = Tabs.GetChildren().OfType<Button>().ToList();
        var pages = Pages.GetChildren().OfType<Control>().ToList();

        for (var index = 0; index < tabs.Count; index++)
        {
            var page = pages[index];

            tabs[index].Pressed += () => ShowPage(page);
        }

        tabs[0].ButtonPressed = true;
        ShowPage(pages[0]);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (IsVisibleInTree() && inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();

            Hide();
        }
    }

    private void ShowPage(Control page)
    {
        _openPage = page;

        foreach (var child in Pages.GetChildren().OfType<Control>())
        {
            child.Visible = child == page;
        }
    }

    private void RestoreWindowModeWhenClosed()
    {
        if (!Visible)
        {
            DisplayTab.RestoreWindowMode();
        }
    }

    private void ResetOpenTab()
    {
        if (_openPage is SettingsTab tab)
        {
            tab.ResetToDefaults();
        }
    }
}
