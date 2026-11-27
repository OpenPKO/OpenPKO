using Godot;

namespace Top.Client.Features.Chat;

public record Emoticon(int Index, Texture2D? Picture)
{
    public string Code => $"#{Index:00}";
}
