using System.Linq;
using Godot;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Chat;

public partial class NoticePopup : MessagePopup
{
    private const float Padding = 40f;

    private const float SmallestWidth = 320f;

    private const float LargestWidth = 480f;

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    public void Open(string text)
    {
        var font = MessageLabel.GetThemeFont(FontName);
        var fontSize = MessageLabel.GetThemeFontSize(FontSizeName);
        var longestLine = text.Split('\n')
            .Max(line => font.GetStringSize(line, HorizontalAlignment.Left, -1f, fontSize).X);

        MessageLabel.Text = text;
        MessageLabel.CustomMinimumSize =
            new Vector2(Mathf.Clamp(Mathf.Ceil(longestLine) + Padding, SmallestWidth, LargestWidth) - Padding, 0f);

        if (Visible)
        {
            ResetSize();

            return;
        }

        OpenCentered();
    }
}
