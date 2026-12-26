using System.Numerics;

namespace Top.Client.Features.NpcDialogs;

public record MarkupPart(MarkupPartKind Kind, string Text = "", Vector2? Point = null, string Place = "");
