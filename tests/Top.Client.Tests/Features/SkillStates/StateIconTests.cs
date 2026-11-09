using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Top.Client.Features.SkillStates;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Skills;

namespace Top.Client.Tests.Features.SkillStates;

public class StateIconTests
{
    private static readonly DateTime Start = new(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc);

    private static SkillState State(int level, params string?[] iconPaths)
    {
        return new SkillState(new SkillStateEntry { Id = 48, Name = "EXP Bonus", LevelIconPaths = iconPaths! }, level,
            null, Start);
    }

    private static SkillState Timed(int id, bool isHarmful, TimeSpan? timeLeft = null, TimeSpan? duration = null)
    {
        return new SkillState(new SkillStateEntry
        {
            Id = id, Name = $"State {id}", IsHarmful = isHarmful, LevelIconPaths = [$"textures/icons/{id}.png"],
        }, 1, timeLeft, Start, duration);
    }

    private static SkillState NoIcon(int id, bool isHarmful)
    {
        return new SkillState(new SkillStateEntry { Id = id, Name = $"State {id}", IsHarmful = isHarmful }, 1, null,
            Start);
    }

    private static string Text(LocalizedText text)
    {
        return text.Key + ":" + string.Join(",", (text.Arguments ?? new Dictionary<string, object>())
            .OrderBy(argument => argument.Key)
            .Select(argument => $"{argument.Key}={argument.Value}"));
    }

    [TestCase(1, "a1")]
    [TestCase(2, "a2")]
    [TestCase(3, "a1")]
    [TestCase(4, "a1")]
    public void The_icon_of_a_state_is_the_name_of_its_level_or_the_first_name(int level, string expected)
    {
        Assert.That(State(level, "a1", "a2", null).IconPath, Is.EqualTo(expected));
    }

    [Test]
    public void A_state_with_no_first_icon_name_has_no_icon()
    {
        Assert.That(State(2, null, "a2").IconPath, Is.Null);
        Assert.That(State(1).IconPath, Is.Null);
    }

    [Test]
    public void The_fill_is_the_part_of_the_duration_that_has_run_out()
    {
        var state = Timed(29, false, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30));

        Assert.That(state.MeasureFill(Start), Is.EqualTo(1f / 3f).Within(0.0001f));
        Assert.That(state.MeasureFill(Start.AddSeconds(5)), Is.EqualTo(0.5f).Within(0.0001f));
        Assert.That(state.MeasureFill(Start.AddSeconds(20)), Is.EqualTo(1f));
        Assert.That(state.MeasureFill(Start.AddSeconds(30)), Is.EqualTo(1f));
    }

    [Test]
    public void A_state_with_no_time_or_a_time_of_zero_has_no_fill_or_a_full_fill()
    {
        Assert.That(Timed(29, false).MeasureFill(Start.AddSeconds(5)), Is.EqualTo(0f));
        Assert.That(Timed(29, false, TimeSpan.Zero, TimeSpan.Zero).MeasureFill(Start), Is.EqualTo(1f));
    }

    [TestCase(7200.0, "state-icon.hours:hours=2")]
    [TestCase(3600.0, "state-icon.hours:hours=1")]
    [TestCase(3599.9, "state-icon.minutes:minutes=59")]
    [TestCase(840.5, "state-icon.minutes:minutes=14")]
    [TestCase(60.0, "state-icon.minutes:minutes=1")]
    [TestCase(59.9, "state-icon.seconds:seconds=59")]
    [TestCase(45.0, "state-icon.seconds:seconds=45")]
    [TestCase(0.4, "state-icon.seconds:seconds=0")]
    public void The_icon_time_is_hours_minutes_or_seconds_rounded_down(double seconds, string expected)
    {
        Assert.That(Text(StateTime.SelectIconText(TimeSpan.FromSeconds(seconds))), Is.EqualTo(expected));
    }

    [TestCase(845.9, "state-icon.tooltip.minutes-left:level=3,minutes=14,seconds=5")]
    [TestCase(59.0, "state-icon.tooltip.minutes-left:level=3,minutes=0,seconds=59")]
    [TestCase(3900.0, "state-icon.tooltip.hours-left:hours=1,level=3,minutes=5")]
    public void The_tooltip_time_is_minutes_and_seconds_then_hours_and_minutes(double seconds, string expected)
    {
        Assert.That(Text(StateTime.SelectTooltipText(3, TimeSpan.FromSeconds(seconds))), Is.EqualTo(expected));
    }

    [Test]
    public void The_tooltip_of_a_state_with_no_time_has_no_time_limit()
    {
        Assert.That(Text(StateTime.SelectTooltipText(5, null)), Is.EqualTo("state-icon.tooltip.no-time-limit:level=5"));
    }

    [Test]
    public void The_hud_order_has_helpful_and_harmful_halves_in_the_order_the_states_came()
    {
        var order = new StateIconOrder();

        order.Change([Timed(29, false), Timed(39, true), Timed(37, false), Timed(89, true)]);

        Assert.That(order.Helpful.Select(state => state.Id), Is.EqualTo(new[] { 29, 37 }));
        Assert.That(order.Harmful.Select(state => state.Id), Is.EqualTo(new[] { 39, 89 }));
    }

    [Test]
    public void A_new_state_goes_at_the_end_of_its_half_and_the_other_states_keep_their_places()
    {
        var order = new StateIconOrder();

        order.Change([Timed(29, false), Timed(37, false), Timed(40, false)]);
        order.Change([Timed(17, false), Timed(40, false), Timed(29, false)]);

        Assert.That(order.Helpful.Select(state => state.Id), Is.EqualTo(new[] { 29, 40, 17 }));
    }

    [Test]
    public void A_level_change_keeps_the_place_and_gives_the_new_record()
    {
        var order = new StateIconOrder();
        var tempest = Timed(29, false);
        var angelic = Timed(37, false);
        var raised = tempest with { Level = 3 };

        order.Change([tempest, angelic]);
        order.Change([angelic, raised]);

        Assert.That(order.Helpful, Is.EqualTo(new[] { raised, angelic }));
    }

    [Test]
    public void A_state_with_no_icon_shows_in_no_row()
    {
        var order = new StateIconOrder();
        IReadOnlyList<SkillState> states = [NoIcon(5, false), NoIcon(16, true), Timed(29, false), Timed(39, true)];

        order.Change(states);

        Assert.That(order.Helpful.Select(state => state.Id), Is.EqualTo(new[] { 29 }));
        Assert.That(order.Harmful.Select(state => state.Id), Is.EqualTo(new[] { 39 }));
        Assert.That(StateIconOrder.SelectPlateStates(states).Select(state => state.Id), Is.EqualTo(new[] { 39, 29 }));
        Assert.That(StateIconOrder.SelectPartyStates(states).Select(state => state.Id), Is.EqualTo(new[] { 39 }));
    }

    [Test]
    public void The_plate_order_is_the_harmful_states_first_then_the_order_of_the_list()
    {
        IReadOnlyList<SkillState> states = [Timed(29, false), Timed(39, true), Timed(37, false), Timed(89, true)];

        Assert.That(StateIconOrder.SelectPlateStates(states).Select(state => state.Id),
            Is.EqualTo(new[] { 39, 89, 29, 37 }));
    }

    [Test]
    public void A_party_frame_shows_only_the_harmful_states_in_the_order_of_the_list()
    {
        IReadOnlyList<SkillState> states = [Timed(89, true), Timed(29, false), Timed(39, true)];

        Assert.That(StateIconOrder.SelectPartyStates(states).Select(state => state.Id), Is.EqualTo(new[] { 89, 39 }));
    }
}
