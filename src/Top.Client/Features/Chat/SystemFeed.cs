using System;
using Top.Client.UI.Localization;
using Top.Logging;

namespace Top.Client.Features.Chat;

public class SystemFeed(ChatLog chat, Localizer localizer)
{
    public event Action<string>? Announced;

    public void Write(LocalizedText text)
    {
        Write(localizer.Text(text));
    }

    public void Write(string text)
    {
        Log.Info($"system message: {text}");
        chat.Add(new SystemChatMessage(text));
    }

    public void Announce(LocalizedText text)
    {
        Announce(localizer.Text(text));
    }

    public void Announce(string text)
    {
        Write(text);
        Announced?.Invoke(text);
    }
}
