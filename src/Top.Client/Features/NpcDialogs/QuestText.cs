using System.Collections.Generic;
using System.Text;
using Godot;

namespace Top.Client.Features.NpcDialogs;

public partial class QuestText : RichTextLabel
{
    private const string Indent = "    ";

    private IReadOnlyList<MarkupPart> _parts = [];

    [Signal]
    public delegate void LinkClickedEventHandler(int partIndex);

    public override void _Ready()
    {
        MetaClicked += meta => EmitSignal(SignalName.LinkClicked, meta.AsInt32());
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

    public void ShowParts(IReadOnlyList<MarkupPart> parts)
    {
        _parts = parts;

        Render();
    }

    private static string Escape(string text)
    {
        return text.Replace("[", "[lb]");
    }

    private void Render()
    {
        var markup = new StringBuilder();

        for (var index = 0; index < _parts.Count; index++)
        {
            var part = _parts[index];

            switch (part.Kind)
            {
                case MarkupPartKind.Plain:
                    markup.Append(Escape(part.Text));
                    break;
                case MarkupPartKind.NewLine:
                    markup.Append('\n');
                    break;
                case MarkupPartKind.Indent:
                    markup.Append(Indent);
                    break;
                case MarkupPartKind.Link:
                    markup.Append($"[url={index}][color=#{FindColor(part.Kind).ToHtml()}]{Escape(part.Text)}[/color][/url]");
                    break;
                default:
                    markup.Append($"[b][color=#{FindColor(part.Kind).ToHtml()}]{Escape(part.Text)}[/color][/b]");
                    break;
            }
        }

        Text = markup.ToString();
    }

    private Color FindColor(MarkupPartKind kind)
    {
        return GetThemeColor(kind switch
        {
            MarkupPartKind.Npc => QuestTextStyle.NpcColorName,
            MarkupPartKind.Place => QuestTextStyle.PlaceColorName,
            MarkupPartKind.Item => QuestTextStyle.ItemColorName,
            MarkupPartKind.Target => QuestTextStyle.TargetColorName,
            MarkupPartKind.Muted => QuestTextStyle.MutedColorName,
            _ => QuestTextStyle.LinkColorName
        });
    }
}
