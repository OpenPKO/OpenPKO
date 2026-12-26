using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Craft;

public partial class CraftingGame : CraftGame
{
    private Localizer _localizer = null!;

    private CraftingDie[]? _dice;

    [Export] public CraftingDie FirstDie { get; set; } = null!;

    [Export] public CraftingDie SecondDie { get; set; } = null!;

    [Export] public CraftingDie ThirdDie { get; set; } = null!;

    [Export] public Label Sum { get; set; } = null!;

    private IReadOnlyList<CraftingDie> Dice => _dice ??= [FirstDie, SecondDie, ThirdDie];

    public override void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void Reset()
    {
        StopRolling();
        Sum.Visible = false;

        SetRandomFaces(isIdle: true);
    }

    public override void StartRun(CraftSession session)
    {
        Sum.Visible = false;

        StartRolling();
    }

    public override void ShowResult(CraftResult result)
    {
        StopRolling();

        if (ParseFaces(result.Text) is not { } faces)
        {
            Sum.Visible = false;

            return;
        }

        for (var index = 0; index < faces.Count; index++)
        {
            Dice[index].SetFace(faces[index], isIdle: false);
        }

        Sum.Text = _localizer.Text("craft.dice.sum", new Dictionary<string, object> { ["sum"] = faces.Sum() });
        Sum.Visible = true;
    }

    protected override void Roll()
    {
        SetRandomFaces(isIdle: false);
    }

    private void SetRandomFaces(bool isIdle)
    {
        foreach (var die in Dice)
        {
            die.SetFace(Random.Shared.Next(CraftingDie.FirstFace, CraftingDie.LastFace + 1), isIdle);
        }
    }

    private IReadOnlyList<int>? ParseFaces(string text)
    {
        var faces = text.Split(',')
            .Select(part => int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var face)
                ? face
                : 0)
            .ToArray();

        return faces.Length == Dice.Count
               && faces.All(face => face is >= CraftingDie.FirstFace and <= CraftingDie.LastFace)
            ? faces
            : null;
    }
}
