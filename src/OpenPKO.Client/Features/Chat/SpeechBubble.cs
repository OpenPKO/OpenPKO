using Godot;
using OpenPKO.Client.Features.Characters;

namespace OpenPKO.Client.Features.Chat;

public partial class SpeechBubble : PanelContainer
{
    private const float LifeSeconds = 5f;

    private const float GrowSeconds = 0.083f;

    private const float ShrinkSeconds = 0.067f;

    private const float SmallestScale = 0.1f;

    private const float WrapWidth = 240f;

    private const float NameplateGap = 4f;

    private const int MostLines = 3;

    private const string Ellipsis = "...";

    private float _age;

    [Export] public ChatTextLabel TextLabel { get; set; } = null!;

    public Nameplate Speaker { get; private set; } = null!;

    public void Show(Nameplate speaker, ChatText text)
    {
        Speaker = speaker;
        Speaker.IsSpeaking = true;
        _age = 0f;

        TextLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        TextLabel.SetChatText(text);

        var width = Mathf.Min(TextLabel.GetContentWidth(), WrapWidth);

        TextLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        TextLabel.CustomMinimumSize = new Vector2(width, 0f);
        TextLabel.Size = new Vector2(width, TextLabel.Size.Y);

        if (TextLabel.GetLineCount() > MostLines)
        {
            SetTrimmedText(text, FindCutLength(text));
        }

        UpdateTransform();
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;

        if (_age >= LifeSeconds || !IsInstanceValid(Speaker))
        {
            End();

            return;
        }

        Visible = Speaker.IsInsideTree() && Speaker.Visible;

        if (Visible)
        {
            UpdateTransform();
        }
    }

    private int FindCutLength(ChatText text)
    {
        var fits = 0;
        var tooLong = text.Length;

        while (tooLong - fits > 1)
        {
            var middle = (fits + tooLong) / 2;

            SetTrimmedText(text, middle);

            if (TextLabel.GetLineCount() > MostLines)
            {
                tooLong = middle;
            }
            else
            {
                fits = middle;
            }
        }

        return fits;
    }

    private void SetTrimmedText(ChatText text, int length)
    {
        TextLabel.SetChatText(text.Take(length));
        TextLabel.AddText(Ellipsis);
    }

    private void End()
    {
        if (IsInstanceValid(Speaker))
        {
            Speaker.IsSpeaking = false;
        }

        QueueFree();
    }

    private void UpdateTransform()
    {
        ResetSize();

        PivotOffset = new Vector2(Size.X / 2f, Size.Y);
        Position = Speaker.TopCentre - new Vector2(0f, NameplateGap * Speaker.DrawScale) - PivotOffset;
        Scale = Vector2.One * (Speaker.DrawScale * MeasureGrowth());
    }

    private float MeasureGrowth()
    {
        if (_age < GrowSeconds)
        {
            return Mathf.Lerp(SmallestScale, 1f, _age / GrowSeconds);
        }

        var shrinkStart = LifeSeconds - ShrinkSeconds;

        return _age > shrinkStart ? Mathf.Lerp(1f, SmallestScale, (_age - shrinkStart) / ShrinkSeconds) : 1f;
    }
}
