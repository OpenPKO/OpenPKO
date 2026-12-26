using System.Globalization;
using Godot;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Features.Combat;

public partial class FightInviteWindowRow : HBoxContainer
{
    private const float RowHeight = 30f;

    private const float DuelRowHeight = 40f;

    private static readonly Vector2 LevelSize = new(30f, 20f);

    private static readonly Vector2 DuelLevelSize = new(40f, 26f);

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label ClassLabel { get; set; } = null!;

    [Export] public Label RecordLabel { get; set; } = null!;

    public void SetMember(FightMember member, bool isMainCharacter, bool isDuel)
    {
        CustomMinimumSize = new Vector2(0f, isDuel ? DuelRowHeight : RowHeight);
        LevelLabel.CustomMinimumSize = isDuel ? DuelLevelSize : LevelSize;
        LevelLabel.ThemeTypeVariation = isDuel ? FightInviteWindowStyle.DuelLevel : FightInviteWindowStyle.Level;
        LevelLabel.Text = member.Level.ToString(CultureInfo.InvariantCulture);
        NameLabel.Text = member.Name;
        NameLabel.ThemeTypeVariation = (isMainCharacter, isDuel) switch
        {
            (true, true) => FightInviteWindowStyle.MainCharacterDuelName,
            (true, false) => FightInviteWindowStyle.MainCharacterName,
            (false, true) => FightInviteWindowStyle.DuelName,
            (false, false) => FightInviteWindowStyle.Name
        };
        ClassLabel.Text = member.ClassName;
        RecordLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{member.WinCount}/{member.FightCount}");
    }
}
