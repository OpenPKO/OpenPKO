using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Craft;

public partial class CookingGame : CraftGame
{
    private const int MarkPercent = 75;

    [Export] public ProgressBar Bar { get; set; } = null!;

    [Export] public Control Mark { get; set; } = null!;

    [Export] public Label MarkCaption { get; set; } = null!;

    public override bool HasRunBar => true;

    public override void Setup(Localizer localizer)
    {
        var ratio = MarkPercent / 100f;

        Mark.AnchorLeft = ratio;
        Mark.AnchorRight = ratio;
        MarkCaption.AnchorLeft = ratio;
        MarkCaption.AnchorRight = ratio;
        localizer.Bind(MarkCaption, Label.PropertyName.Text, "craft.cooking.mark",
            () => new Dictionary<string, object> { ["percent"] = MarkPercent });
    }

    public override void Reset()
    {
        Bar.Value = 0;
    }

    public override void StartRun(CraftSession session)
    {
        FillBar(session);
    }

    public override void Animate(double delta, CraftSession session)
    {
        FillBar(session);
    }

    private void FillBar(CraftSession session)
    {
        if ((session.Stage is CraftStage.Running or CraftStage.WaitingForResult) && session.RunTime > TimeSpan.Zero)
        {
            Bar.Value = 1 - (session.RunTimeLeft / session.RunTime);
        }
    }
}
