using GdUnit4;
using Godot;
using Top.Client.Features.Hud;
using Top.Client.Messages.Play.Data;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class BoatFrameTests
{
    private const string FramePath = "res://Features/Hud/BoatFrame.tscn";

    [TestCase]
    public void A_boat_shows_its_name_its_level_its_durability_and_its_fuel()
    {
        var frame = AddFrame();

        frame.ShowBoat(CreateBoat() with { Level = 24, Health = 1800, MaxHealth = 2400, Mana = 450, MaxMana = 900 });

        AssertThat(frame.NameLabel.Text).IsEqual("Black Pearl");
        AssertThat(frame.LevelLabel.Text).IsEqual("24");
        AssertThat(frame.DurabilityLabel.Text).IsEqual("1800 / 2400");
        AssertThat(frame.DurabilityBar.Ratio).IsEqual(0.75f);
        AssertThat(frame.FuelLabel.Text).IsEqual("450 / 900");
        AssertThat(frame.FuelBar.Ratio).IsEqual(0.5f);
        AssertThat(frame.Ring.State).IsEqual(PortraitRingState.Normal);
    }

    [TestCase]
    public void A_boat_with_level_thresholds_shows_its_experience_percent()
    {
        var frame = AddFrame();

        frame.ShowBoat(CreateBoat() with { Experience = 150, LevelThreshold = 100, NextLevelThreshold = 200 });

        AssertThat(frame.ExperienceRow.Visible).IsTrue();
        AssertThat(frame.ExperienceLabel.Text).IsEqual("50.00%");
    }

    [TestCase]
    public void A_boat_with_no_level_thresholds_shows_no_experience()
    {
        var frame = AddFrame();

        frame.ShowBoat(CreateBoat() with { Experience = 150, LevelThreshold = 0, NextLevelThreshold = 0 });

        AssertThat(frame.ExperienceRow.Visible).IsFalse();
    }

    [TestCase]
    public void A_sunk_boat_shows_the_dead_ring()
    {
        var frame = AddFrame();

        frame.ShowBoat(CreateBoat() with { Health = 0 });

        AssertThat(frame.Ring.State).IsEqual(PortraitRingState.Dead);
    }

    private static CharacterState CreateBoat()
    {
        return new CharacterState(0xB0003364, CharacterControlType.Player, 310, "Black Pearl",
            System.Numerics.Vector2.Zero, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0,
            4.8f, null, new ShipLook(1, 2, 3), 20, "Seawind");
    }

    private static BoatFrame AddFrame()
    {
        var frame = GD.Load<PackedScene>(FramePath).Instantiate<BoatFrame>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(frame);
        frame.Setup(new CharacterTable([]), null!, new RigTable([]), new ShipTable([]), new ShipPartTable([]),
            new Localizer("en"));

        return AutoFree(frame)!;
    }
}
