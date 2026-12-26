namespace OpenPKO.Client.Features.MainMenu;

public record MainMenuPayload(
    string? LostConnectionText = null,
    string? ThemeNotice = null,
    bool IsContentMissing = false);
