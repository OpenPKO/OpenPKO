using System;
using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Hud;

public partial class ZoneLine : HBoxContainer
{
    private const string LevelUpKey = "hud.level-up.word";

    private Localizer _localizer = null!;

    [Export] public ZoneLineKind Kind { get; set; }

    [Export] public Label TypeWord { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void ShowZone(ZoneType? type)
    {
        Visible = type != null;

        if (type is { } zoneType)
        {
            _localizer.Bind(TypeWord, Label.PropertyName.Text, ToKey(zoneType));
            TypeWord.ThemeTypeVariation = ToWordVariation(zoneType);
        }
    }

    public void ShowLevelUp()
    {
        Visible = true;
        _localizer.Bind(TypeWord, Label.PropertyName.Text, LevelUpKey);
        TypeWord.ThemeTypeVariation = ZoneLineStyle.LevelUpBannerWord;
    }

    private static string ToKey(ZoneType type)
    {
        return type switch
        {
            ZoneType.City => "hud.zone.city",
            ZoneType.Field => "hud.zone.field",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The zone line has no word for this type.")
        };
    }

    private StringName ToWordVariation(ZoneType type)
    {
        if (Kind == ZoneLineKind.Banner)
        {
            return ZoneLineStyle.BannerWord;
        }

        return type switch
        {
            ZoneType.City => ZoneLineStyle.CityWord,
            ZoneType.Field => ZoneLineStyle.FieldWord,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The zone line has no style for this type.")
        };
    }
}
