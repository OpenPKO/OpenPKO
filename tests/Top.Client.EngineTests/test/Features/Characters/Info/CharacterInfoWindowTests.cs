using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Characters.Info;
using Top.Client.Messages.Play.Data;
using Top.Client.UI.Localization;
using Top.Contracts;
using Top.Contracts.Tables.Characters;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Characters.Info;

[TestSuite]
[RequireGodotRuntime]
public class CharacterInfoWindowTests
{
    private const string WindowPath = "res://Features/Characters/Info/CharacterInfoWindow.tscn";

    private const int SwordsmanJob = 1;

    private const int StrengthRow = 0;

    private const int AgilityRow = 1;

    private const int AttackSpeedRow = 4;

    private const int DodgeRow = 2;

    private const string NoGuildText = "\u2014";

    private const char MiddleDot = '\u00B7';

    private static readonly Vector2 WindowPosition = new(120, 80);

    [TestCase]
    public void An_opened_window_shows_the_header_lines_of_the_player()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        AssertThat(window.NameValue.Text).IsEqual("Ravenmoor");
        AssertThat(window.JobValue.Text).IsEqual("Swordsman");
        AssertThat(window.GuildValue.Text).IsEqual("Black Tide");
        AssertThat(window.LevelValue.Text).IsEqual("45");
        AssertThat(window.ExperienceValue.Text).IsEqual("62.00%");
        AssertThat(window.HealthValue.Text).IsEqual("1840 / 2210");
        AssertThat(window.ManaValue.Text).IsEqual("312 / 480");
        AssertThat(window.RebirthLevelValue.Text).IsEqual("1");
        AssertThat(window.RebirthExperienceValue.Text).IsEqual("3000000000");
        AssertThat(window.SkillPointsValue.Text).IsEqual("2");
        AssertThat(window.StatPointsValue.Text).IsEqual("5");
        AssertThat(window.FameValue.Text).IsEqual("128");
    }

    [TestCase]
    public void A_stat_row_shows_the_base_the_signed_bonus_and_the_total()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        var strength = RowAt(window.BaseStats, StrengthRow);
        AssertThat(strength.Name.Text).IsEqual("STR");
        AssertThat(strength.Base.Text).IsEqual("48");
        AssertThat(strength.Bonus.Text).IsEqual("+12");
        AssertThat(strength.Bonus.ThemeTypeVariation.ToString()).IsEqual(CharacterInfoStyle.StatBonus.ToString());
        AssertThat(strength.Total.Text).IsEqual("60");
    }

    [TestCase]
    public void A_stat_with_no_bonus_shows_an_empty_bonus()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        var agility = RowAt(window.BaseStats, AgilityRow);
        AssertThat(agility.Base.Text).IsEqual("22");
        AssertThat(agility.Bonus.Text).IsEmpty();
        AssertThat(agility.Total.Text).IsEqual("22");
    }

    [TestCase]
    public void A_debuff_shows_a_negative_bonus_with_a_minus_sign_in_the_negative_variation()
    {
        var window = AddWindow();
        var player = BuildPlayer();

        window.SetPlayer(player with
        {
            Stats = new Dictionary<CharacterStat, int>(player.Stats)
            {
                [CharacterStat.Agility] = 17, [CharacterStat.DodgeRate] = 24,
            },
        });
        window.Show();

        var agility = RowAt(window.BaseStats, AgilityRow);
        var dodge = RowAt(window.DefenseStats, DodgeRow);
        AssertThat(agility.Bonus.Text).IsEqual("\u22125");
        AssertThat(agility.Bonus.ThemeTypeVariation.ToString())
            .IsEqual(CharacterInfoStyle.NegativeStatBonus.ToString());
        AssertThat(agility.Total.Text).IsEqual("17");
        AssertThat(dodge.Name.Text).IsEqual("Dodge");
        AssertThat(dodge.Bonus.Text).IsEqual("\u221210");
    }

    [TestCase]
    public void A_bonus_that_goes_back_to_zero_leaves_the_negative_variation()
    {
        var window = AddWindow();
        var player = BuildPlayer();

        window.Show();
        window.SetPlayer(player with
        {
            Stats = new Dictionary<CharacterStat, int>(player.Stats) { [CharacterStat.Agility] = 17 },
        });
        window.SetPlayer(player);

        var agility = RowAt(window.BaseStats, AgilityRow);
        AssertThat(agility.Bonus.Text).IsEmpty();
        AssertThat(agility.Bonus.ThemeTypeVariation.ToString()).IsEqual(CharacterInfoStyle.StatBonus.ToString());
    }

    [TestCase]
    public void Attack_speed_shows_one_hundred_thousand_divided_by_the_attack_interval()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        var attackSpeed = RowAt(window.AttackStats, AttackSpeedRow);
        AssertThat(attackSpeed.Name.Text).IsEqual("Attack speed");
        AssertThat(attackSpeed.Base.Text).IsEqual("100");
        AssertThat(attackSpeed.Bonus.Text).IsEqual("+11");
        AssertThat(attackSpeed.Total.Text).IsEqual("111");
    }

    [TestCase]
    public void No_guild_shows_a_dash_in_the_empty_variation()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer() with { GuildId = 0, GuildName = string.Empty });
        window.Show();

        AssertThat(window.GuildValue.Text).IsEqual(NoGuildText);
        AssertThat(window.GuildValue.ThemeTypeVariation.ToString())
            .IsEqual(CharacterInfoStyle.EmptyLineValue.ToString());
    }

    [TestCase]
    public void A_long_name_job_and_guild_end_with_an_ellipsis_and_do_not_change_the_window_width()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        var width = window.GetCombinedMinimumSize().X;

        window.SetPlayer(BuildPlayer() with
        {
            Name = "Captainbloodbeardthesecond", Job = SwordsmanJob + 1,
            GuildName = "Order of the Northern Storm Sea and of the Southern Isles",
        });

        AssertThat(window.JobValue.Text).IsEqual("Sharpshooter of the Northern Seas and the Southern Isles");
        AssertThat(window.GetCombinedMinimumSize().X).IsEqual(width);

        foreach (var value in new[] { window.NameValue, window.JobValue, window.GuildValue })
        {
            AssertThat(value.TextOverrunBehavior).IsEqual(TextServer.OverrunBehavior.TrimEllipsis);
        }
    }

    [TestCase]
    public async Task A_cut_job_shows_its_full_text_in_a_hint_on_hover()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer() with { Job = SwordsmanJob + 1 });
        window.Show();
        await NextFrame();
        window.JobValue.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(window.LineTooltip.Visible).IsTrue();
        AssertThat(window.LineTooltip.TitleLabel.Text).IsEqual("Job");
        AssertThat(window.LineTooltip.TextLabel.Text).IsEqual("Sharpshooter of the Northern Seas and the Southern Isles");

        window.JobValue.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(window.LineTooltip.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_job_that_fits_shows_no_hint_on_hover()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();
        await NextFrame();
        window.JobValue.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(window.LineTooltip.Visible).IsFalse();
    }

    [TestCase]
    public void The_attack_speed_hint_shows_base_bonus_total_and_attacks_per_second()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();
        window.AttackStats.GetChild<Control>(AttackSpeedRow).EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(window.StatTooltip.Visible).IsTrue();
        AssertThat(TooltipRowsOf(window)).ContainsExactly("Attack speed", "Base 100", "Bonus +11", "Total 111",
            "Attacks per second 1.11");

        window.AttackStats.GetChild<Control>(AttackSpeedRow).EmitSignal(Control.SignalName.MouseExited);

        AssertThat(window.StatTooltip.Visible).IsFalse();
    }

    [TestCase]
    public void The_stat_tooltip_follows_the_pointer_on_its_right()
    {
        var window = AddWindow();
        var row = window.AttackStats.GetChild<Control>(AttackSpeedRow);
        var pointer = new Vector2(200, 150);

        window.SetPlayer(BuildPlayer());
        window.Show();
        row.EmitSignal(Control.SignalName.MouseEntered);
        row.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseMotion { GlobalPosition = pointer });

        AssertThat(window.StatTooltip.GlobalPosition.X).IsBetween(pointer.X + 1, pointer.X + 40);
        AssertThat(window.StatTooltip.GlobalPosition.Y).IsEqual(pointer.Y);
    }

    [TestCase]
    public void A_hidden_window_shows_the_last_player_when_it_opens()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.SetPlayer(BuildPlayer() with { StatPoints = 7 });
        window.Show();

        AssertThat(window.StatPointsValue.Text).IsEqual("7");
    }

    [TestCase]
    public void An_open_window_shows_each_change_of_the_player()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();
        window.SetPlayer(BuildPlayer() with { Fame = 200 });

        AssertThat(window.FameValue.Text).IsEqual("200");
    }

    [TestCase]
    public void Each_base_stat_has_a_spend_point_button_while_the_player_has_stat_points()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        AssertThat(BaseRows(window).Select(row => row.SpendPointButton!.Visible))
            .ContainsExactly(true, true, true, true, true);
        AssertThat(BaseRows(window).Select(row => row.SpendPointButton!.Text)).ContainsExactly("add", "add", "add", "add", "add");
    }

    [TestCase]
    public async Task At_zero_stat_points_the_spend_point_buttons_hide_and_the_columns_do_not_move()
    {
        var window = AddWindow();
        var tree = (SceneTree)Engine.GetMainLoop();

        window.SetPlayer(BuildPlayer());
        window.Show();
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        var totals = AllRows(window).Select(row => row.Total.GlobalPosition).ToList();
        var size = window.Size;

        window.SetPlayer(BuildPlayer() with { StatPoints = 0 });
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        AssertThat(BaseRows(window).Select(row => row.SpendPointButton!.Visible))
            .ContainsExactly(false, false, false, false, false);
        AssertThat(AllRows(window).Select(row => row.Total.GlobalPosition)).ContainsExactly(totals);
        AssertThat(window.Size).IsEqual(size);
    }

    [TestCase]
    public void A_click_on_a_spend_point_button_asks_to_spend_a_point_on_its_stat()
    {
        var window = AddWindow();
        var requested = new List<CharacterStat>();

        window.StatPointSpendRequested += requested.Add;
        window.SetPlayer(BuildPlayer());
        window.Show();

        foreach (var row in BaseRows(window))
        {
            row.SpendPointButton!.EmitSignal(BaseButton.SignalName.Pressed);
        }

        AssertThat(requested).ContainsExactly(CharacterStat.Strength, CharacterStat.Agility,
            CharacterStat.Constitution, CharacterStat.Spirit, CharacterStat.Accuracy);
        AssertThat(window.StatPointsValue.Text).IsEqual("5");
    }

    [TestCase]
    public void The_close_button_closes_the_window()
    {
        var window = AddWindow();

        window.Show();
        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public void No_text_in_the_window_uses_a_middle_dot()
    {
        var window = AddWindow();

        window.SetPlayer(BuildPlayer());
        window.Show();

        var texts = window.FindChildren("*", nameof(Label), true, false).OfType<Label>().Select(label => label.Text)
            .ToList();

        AssertThat(texts).IsNotEmpty();
        AssertThat(texts.Where(text => text.Contains(MiddleDot))).IsEmpty();
    }

    private static async Task NextFrame()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static List<string> TooltipRowsOf(CharacterInfoWindow window)
    {
        return window.StatTooltip.HoveredTooltip.Lines.GetChildren().OfType<HBoxContainer>()
            .Select(row => string.Join(" ", row.GetChildren().OfType<Label>().Select(label => label.Text)))
            .ToList();
    }

    private static StatRow RowAt(Container stats, int index)
    {
        var row = stats.GetChild(index);

        return new StatRow(row.GetChild<Label>(0), row.GetChild<Label>(1), row.GetChild<Label>(2),
            row.GetChild<Label>(3), row.GetChild(4).GetChildren().OfType<Button>().SingleOrDefault());
    }

    private static List<StatRow> BaseRows(CharacterInfoWindow window)
    {
        return RowsOf(window.BaseStats).ToList();
    }

    private static List<StatRow> AllRows(CharacterInfoWindow window)
    {
        return new[] { window.BaseStats, window.AttackStats, window.DefenseStats, window.VitalityStats }
            .SelectMany(RowsOf).ToList();
    }

    private static IEnumerable<StatRow> RowsOf(Container stats)
    {
        return Enumerable.Range(0, stats.GetChildCount()).Select(index => RowAt(stats, index));
    }

    private static CharacterState BuildPlayer()
    {
        return new CharacterState(1, CharacterControlType.Player, 1, "Ravenmoor", System.Numerics.Vector2.Zero, 0, 0,
            0, 9, "Black Tide", string.Empty, 0, 45, 1840, 2210, 312, 480, SwordsmanJob, 162, 100, 200, 0, 4f, null,
            null, 0, string.Empty)
        {
            SkillPoints = 2,
            StatPoints = 5,
            Fame = 128,
            RebirthLevel = 1,
            RebirthExperience = 3_000_000_000,
            BaseStats = new Dictionary<CharacterStat, int>
            {
                [CharacterStat.Strength] = 48, [CharacterStat.Agility] = 22, [CharacterStat.AttackSpeed] = 1000,
                [CharacterStat.DodgeRate] = 34,
            },
            Stats = new Dictionary<CharacterStat, int>
            {
                [CharacterStat.Strength] = 60, [CharacterStat.Agility] = 22, [CharacterStat.AttackSpeed] = 900,
                [CharacterStat.DodgeRate] = 34,
            },
        };
    }

    private static CharacterInfoWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<CharacterInfoWindow>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(new JobTable(
            [
                new JobEntry { Id = SwordsmanJob, Name = "Swordsman" },
                new JobEntry
                {
                    Id = SwordsmanJob + 1, Name = "Sharpshooter of the Northern Seas and the Southern Isles",
                },
            ]),
            new Localizer("en"));
        window.Hide();

        return AutoFree(window)!;
    }

    private record StatRow(Label Name, Label Base, Label Bonus, Label Total, Button? SpendPointButton);
}
