using System.Text.RegularExpressions;
using Godot;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public partial class ChangelogEntryLabel : RichTextLabel
{
    private string _entry = string.Empty;

    public override void _Ready()
    {
        MetaClicked += address => OpenLink(address.AsString());
        MetaHoverStarted += _ => MouseDefaultCursorShape = CursorShape.PointingHand;
        MetaHoverEnded += _ => MouseDefaultCursorShape = CursorShape.Arrow;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            Render();
        }
    }

    public void SetEntry(string entry)
    {
        _entry = entry;

        Render();
    }

    private static void OpenLink(string address)
    {
        var error = OS.ShellOpen(address);

        if (error != Error.Ok)
        {
            Log.Error($"the browser did not open {address} ({error})");
        }
    }

    private void Render()
    {
        Clear();

        var label = LabelPattern().Match(_entry);

        if (label.Success)
        {
            AddLabel(label.Value);
        }

        var end = label.Length;

        foreach (Match part in PartPattern().Matches(_entry, end))
        {
            AddText(_entry[end..part.Index]);

            if (part.Groups["program"] is { Success: true } program)
            {
                AddProgramName(program.Value);
            }
            else
            {
                AddLink(part.Groups["text"].Value, part.Groups["address"].Value);
            }

            end = part.Index + part.Length;
        }

        AddText(_entry[end..]);
    }

    private void AddLabel(string text)
    {
        PushBold();
        PushColor(GetThemeColor(ChangelogStyle.LabelColorName));
        AddText(text);
        Pop();
        Pop();
    }

    private void AddProgramName(string text)
    {
        PushMono();
        PushColor(GetThemeColor(ChangelogStyle.ProgramNameColorName));
        AddText(text);
        Pop();
        Pop();
    }

    private void AddLink(string text, string address)
    {
        PushMeta(address);
        PushColor(GetThemeColor(ChangelogStyle.LinkColorName));
        AddText(text);
        Pop();
        Pop();
    }

    [GeneratedRegex(@"^\[[^\]]+\](?!\()")]
    private static partial Regex LabelPattern();

    [GeneratedRegex(@"`(?<program>[^`]+)`|\[(?<text>[^\]]+)\]\((?<address>[^)]+)\)")]
    private static partial Regex PartPattern();
}
