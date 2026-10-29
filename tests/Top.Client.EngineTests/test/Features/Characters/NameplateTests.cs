using GdUnit4;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.Messages.Play.Data;
using Top.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class NameplateTests
{
    private const string NameplatePath = "res://Features/Characters/Nameplate.tscn";

    private const uint PlayerWorldId = 20;

    private const uint BoatWorldId = 0xB0003364;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [TestCase]
    public void The_own_boat_shows_the_guild_the_owner_the_durability_bar_and_the_boat_name()
    {
        var player = CreateCharacter(PlayerWorldId, "Seawind", null);
        var boat = CreateCharacter(BoatWorldId, "Black Pearl", new ShipLook(1, 2, 3)) with
        {
            OwnerId = PlayerWorldId,
            OwnerName = "Seawind",
            Health = 1800,
            MaxHealth = 2400
        };

        var nameplate = AddNameplate(boat, player);

        AssertThat(nameplate.GuildLine.Visible).IsTrue();
        AssertThat(nameplate.NameLabel.Text).IsEqual("Seawind");
        AssertThat(nameplate.NameLabel.Visible).IsTrue();
        AssertThat(nameplate.BoatNameLabel.Text).IsEqual("Black Pearl");
        AssertThat(nameplate.BoatNameLabel.Visible).IsTrue();
        AssertThat(nameplate.BoatBar.Visible).IsTrue();
        AssertThat(nameplate.BoatBar.Ratio).IsEqual(0.75f);
        AssertThat(nameplate.BarGroup.Visible).IsFalse();
    }

    [TestCase]
    public void A_character_on_land_shows_no_boat_parts()
    {
        var player = CreateCharacter(PlayerWorldId, "Seawind", null);

        var nameplate = AddNameplate(player, player);

        AssertThat(nameplate.NameLabel.Text).IsEqual("Seawind");
        AssertThat(nameplate.BarGroup.Visible).IsTrue();
        AssertThat(nameplate.BoatBar.Visible).IsFalse();
        AssertThat(nameplate.BoatNameLabel.Visible).IsFalse();
    }

    private static CharacterState CreateCharacter(uint worldId, string name, ShipLook? shipLook)
    {
        return new CharacterState(worldId, CharacterControlType.Player, 1, name, System.Numerics.Vector2.Zero, 0, 0, 0,
            0, "Tide Runners", string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, shipLook, worldId,
            name);
    }

    private static Nameplate AddNameplate(CharacterState character, CharacterState player)
    {
        var target = AutoFree(new Node3D())!;
        var nameplate = AutoFree(GD.Load<PackedScene>(NameplatePath).Instantiate<Nameplate>())!;

        Tree.Root.AddChild(target);

        nameplate.Setup(target, 0f, character, new NameplateRule(player, false, false),
            new Localizer("en"));

        Tree.Root.AddChild(nameplate);

        return nameplate;
    }
}
