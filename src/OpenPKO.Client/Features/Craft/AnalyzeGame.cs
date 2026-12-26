using System;
using System.Globalization;
using Godot;

namespace OpenPKO.Client.Features.Craft;

public partial class AnalyzeGame : CraftGame
{
    private const int SmallestNumber = 10_000;

    private const int LargestNumber = 99_999;

    [Export] public Label Target { get; set; } = null!;

    [Export] public Label Number { get; set; } = null!;

    public override void Reset()
    {
        StopRolling();
        Target.Text = IdleText;
        Target.ThemeTypeVariation = AnalyzeGameStyle.IdleNumber;
        Number.Text = IdleText;
        Number.ThemeTypeVariation = AnalyzeGameStyle.IdleNumber;
    }

    public override void StartRun(CraftSession session)
    {
        Target.Text = session.RunText;
        Target.ThemeTypeVariation = AnalyzeGameStyle.Number;
        Number.ThemeTypeVariation = AnalyzeGameStyle.Number;

        StartRolling();
    }

    public override void ShowResult(CraftResult result)
    {
        StopRolling();
        Number.Text = result.Text;
        Number.ThemeTypeVariation = result.IsSuccess ? AnalyzeGameStyle.SuccessNumber : AnalyzeGameStyle.FailedNumber;
    }

    protected override void Roll()
    {
        Number.Text = Random.Shared.Next(SmallestNumber, LargestNumber + 1).ToString(CultureInfo.InvariantCulture);
    }
}
