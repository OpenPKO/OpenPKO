namespace OpenPKO.Client.Features.Chat;

public record ChatTextPart(string Text, int? EmoticonIndex = null)
{
    public int Length => EmoticonIndex == null ? Text.Length : 1;
}
