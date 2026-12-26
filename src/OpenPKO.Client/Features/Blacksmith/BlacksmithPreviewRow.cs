using Godot;

namespace OpenPKO.Client.Features.Blacksmith;

public record BlacksmithPreviewRow(
    string Label,
    string Value,
    string? Next = null,
    Color? GemColor = null,
    bool HasEmptySocket = false,
    BlacksmithPreviewRowTone Tone = BlacksmithPreviewRowTone.Normal);
