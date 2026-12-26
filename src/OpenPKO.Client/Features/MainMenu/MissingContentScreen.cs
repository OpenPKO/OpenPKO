using System.IO;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.MainMenu;

public partial class MissingContentScreen : Screen
{
    private string _contentFolder = string.Empty;

    [Signal]
    public delegate void ExitPressedEventHandler();

    [Export] public StepBlock Block { get; set; } = null!;

    [Export] public LineEdit FolderEdit { get; set; } = null!;

    [Export] public Button OpenFolderButton { get; set; } = null!;

    [Export] public Button ExitButton { get; set; } = null!;

    protected override Control NavigationStart => OpenFolderButton;

    public void Setup(string contentFolder)
    {
        _contentFolder = contentFolder;
    }

    public override void _Ready()
    {
        FolderEdit.Text = _contentFolder;

        OpenFolderButton.Pressed += OpenGameFolder;
        ExitButton.Pressed += RaiseExitPressed;

        Block.AcceptRequested += OpenGameFolder;

        LinkHorizontally(ExitButton, OpenFolderButton);
        ChainFocus(FolderEdit, ExitButton, OpenFolderButton);
    }

    private void OpenGameFolder()
    {
        var gameFolder = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(_contentFolder)) ?? _contentFolder;

        var error = OS.ShellShowInFileManager(gameFolder);

        if (error != Error.Ok)
        {
            Log.Error($"the file manager did not open {gameFolder} ({error})");
        }
    }

    private void RaiseExitPressed()
    {
        EmitSignal(SignalName.ExitPressed);
    }
}
