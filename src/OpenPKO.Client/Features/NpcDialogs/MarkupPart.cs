using System.Numerics;

namespace OpenPKO.Client.Features.NpcDialogs;

public record MarkupPart(MarkupPartKind Kind, string Text = "", Vector2? Point = null, string Place = "");
