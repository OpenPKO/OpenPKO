using Godot;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Inventory;

public record ItemSocket(LocalizedText Name, Color Color, string? Bonus);
