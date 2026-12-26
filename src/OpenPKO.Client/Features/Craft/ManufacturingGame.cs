using System;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Craft;

public partial class ManufacturingGame : CraftGame
{
    private Localizer _localizer = null!;

    [Export] public Label QualityWord { get; set; } = null!;

    public override void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void Reset()
    {
        StopRolling();
        QualityWord.Text = IdleText;
        QualityWord.ThemeTypeVariation = ManufacturingGameStyle.IdleQualityWord;
    }

    public override void StartRun(CraftSession session)
    {
        QualityWord.ThemeTypeVariation = ManufacturingGameStyle.QualityWord;

        StartRolling();
    }

    public override void ShowResult(CraftResult result)
    {
        StopRolling();
        QualityWord.Text = _localizer.Text(ManufacturingQuality.WordKeyOf(ManufacturingQuality.Parse(result.Text)));
        QualityWord.ThemeTypeVariation = result.IsSuccess
            ? ManufacturingGameStyle.SuccessQualityWord
            : ManufacturingGameStyle.FailedQualityWord;
    }

    protected override void Roll()
    {
        var quality = Random.Shared.Next(1, ManufacturingQuality.Best + 1);

        QualityWord.Text = _localizer.Text(ManufacturingQuality.WordKeyOf(quality));
    }
}
