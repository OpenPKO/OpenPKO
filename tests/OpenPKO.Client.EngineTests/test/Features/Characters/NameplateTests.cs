using System;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class NameplateTests
{
    private const string NameplatePath = "res://Features/Characters/Nameplate.tscn";

    private const uint PlayerWorldId = 20;

    private const uint MonsterWorldId = 30;

    private const uint ShipWorldId = 0xB0003364;

    private const uint LeaderWorldId = 4;

    private const uint TeamMateWorldId = 5;

    private const uint StrangerWorldId = 6;

    private const uint NpcWorldId = 2952800458;

    private const int GuildId = 7;

    private const int StateId = 1;

    private const int SetStallStateId = 99;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [TestCase]
    public void The_own_ship_shows_the_guild_the_owner_the_durability_bar_and_the_ship_name()
    {
        var player = CreateCharacter(PlayerWorldId, "Seawind", null);
        var ship = CreateCharacter(ShipWorldId, "Black Pearl", new ShipLook(1, 2, 3)) with
        {
            OwnerId = PlayerWorldId,
            OwnerName = "Seawind",
            Hp = 1800,
            MaxHp = 2400
        };

        var nameplate = AddNameplate(ship, player);

        AssertThat(nameplate.GuildLine.Visible).IsTrue();
        AssertThat(nameplate.NameLabel.Text).IsEqual("Seawind");
        AssertThat(nameplate.NameLabel.Visible).IsTrue();
        AssertThat(nameplate.ShipNameLabel.Text).IsEqual("Black Pearl");
        AssertThat(nameplate.ShipNameLabel.Visible).IsTrue();
        AssertThat(nameplate.ShipBar.Visible).IsTrue();
        AssertThat(nameplate.ShipBar.Ratio).IsEqual(0.75f);
        AssertThat(nameplate.BarGroup.Visible).IsFalse();
    }

    [TestCase]
    public void A_character_on_land_shows_no_ship_parts()
    {
        var player = CreateCharacter(PlayerWorldId, "Seawind", null);

        var nameplate = AddNameplate(player, player);

        AssertThat(nameplate.NameLabel.Text).IsEqual("Seawind");
        AssertThat(nameplate.BarGroup.Visible).IsTrue();
        AssertThat(nameplate.ShipBar.Visible).IsFalse();
        AssertThat(nameplate.ShipNameLabel.Visible).IsFalse();
    }

    [TestCase]
    public void The_own_character_has_the_level_cell_and_the_hp_and_sp_bars_next_to_it()
    {
        var player = CreateCharacter(PlayerWorldId, "Seawind", null);

        var nameplate = AddNameplate(player, player);

        AssertThat(nameplate.BarGroup.LevelCell.Visible).IsTrue();
        AssertThat(nameplate.BarGroup.CustomMinimumSize).IsEqual(new Vector2(103f, 19f));
    }

    [TestCase]
    public void A_monster_has_a_thin_bar_and_no_level_cell()
    {
        var player = CreateCharacter(PlayerWorldId, "Seawind", null);
        var monster = CreateCharacter(MonsterWorldId, "Wild Boar", null) with
        {
            ControlType = CharacterControlType.Monster
        };

        var nameplate = AddNameplate(monster, player);

        AssertThat(nameplate.BarGroup.LevelCell.Visible).IsFalse();
        AssertThat(nameplate.BarGroup.CustomMinimumSize).IsEqual(new Vector2(84f, 8f));
    }

    [TestCase]
    public void With_no_key_held_the_own_character_the_own_ship_and_a_team_mate_are_named_and_barred()
    {
        var player = Member(PlayerWorldId);

        AssertShows(AddNameplate(player, player), isNamed: true, isBarred: true);
        AssertShows(AddNameplate(Ship(ShipWorldId, PlayerWorldId), player), isNamed: true, isBarred: true);
        AssertShows(AddNameplate(Member(TeamMateWorldId), player), isNamed: true, isBarred: true);
    }

    [TestCase]
    public void With_no_key_held_an_npc_is_named_with_no_bar_and_strangers_and_monsters_are_not_named()
    {
        var player = Member(PlayerWorldId);

        AssertShows(AddNameplate(Npc(), player), isNamed: true, isBarred: false);
        AssertShows(AddNameplate(Stranger(CharacterControlType.Player), player), isNamed: false, isBarred: false);
        AssertShows(AddNameplate(Stranger(CharacterControlType.Monster), player), isNamed: false, isBarred: false);
    }

    [TestCase]
    public void With_the_show_all_key_held_every_character_is_named_and_all_but_an_npc_are_barred()
    {
        var player = Solo();
        var own = AddNameplate(player, player);
        var stranger = AddNameplate(Stranger(CharacterControlType.Player), player);
        var monster = AddNameplate(Stranger(CharacterControlType.Monster), player);
        var npc = AddNameplate(Npc(), player);

        foreach (var nameplate in new[] { own, stranger, monster, npc })
        {
            nameplate.ChangeNameKeys(true, false);
        }

        AssertShows(own, isNamed: true, isBarred: true);
        AssertShows(stranger, isNamed: true, isBarred: true);
        AssertShows(monster, isNamed: true, isBarred: true);
        AssertShows(npc, isNamed: true, isBarred: false);
    }

    [TestCase]
    public void With_the_show_team_key_held_only_a_team_leader_and_the_ship_of_a_team_leader_are_named_and_barred()
    {
        var player = Member(PlayerWorldId);
        var leader = AddNameplate(Member(LeaderWorldId), player);
        var leaderShip = AddNameplate(Ship(ShipWorldId, LeaderWorldId, LeaderWorldId), player);
        var teamMate = AddNameplate(Member(TeamMateWorldId), player);
        var npc = AddNameplate(Npc(), player);
        var own = AddNameplate(player, player);

        foreach (var nameplate in new[] { leader, leaderShip, teamMate, npc, own })
        {
            nameplate.ChangeNameKeys(false, true);
        }

        AssertShows(leader, isNamed: true, isBarred: true);
        AssertShows(leaderShip, isNamed: true, isBarred: true);
        AssertShows(teamMate, isNamed: false, isBarred: false);
        AssertShows(npc, isNamed: false, isBarred: false);
        AssertShows(own, isNamed: false, isBarred: false);
    }

    [TestCase(CharacterControlType.Player)]
    [TestCase(CharacterControlType.Monster)]
    public void A_hovered_or_attacked_character_is_named_and_barred(CharacterControlType controlType)
    {
        var player = Solo();
        var nameplate = AddNameplate(Stranger(controlType), player);

        nameplate.ChangePick(true, false);

        AssertShows(nameplate, isNamed: true, isBarred: true);

        nameplate.ChangePick(false, false);

        AssertShows(nameplate, isNamed: false, isBarred: false);
    }

    [TestCase]
    public void A_hovered_npc_is_named_with_no_bar()
    {
        var player = Solo();
        var nameplate = AddNameplate(Npc(), player);

        nameplate.ChangePick(true, false);

        AssertShows(nameplate, isNamed: true, isBarred: false);
    }

    [TestCase]
    public void An_attacked_monster_is_named_and_barred_with_the_show_team_key_held()
    {
        var player = Solo();
        var nameplate = AddNameplate(Stranger(CharacterControlType.Monster), player);

        nameplate.ChangeNameKeys(false, true);
        nameplate.ChangePick(true, false);

        AssertShows(nameplate, isNamed: true, isBarred: true);
    }

    [TestCase]
    public void A_monster_in_the_area_marker_is_named_and_barred()
    {
        var player = Solo();
        var nameplate = AddNameplate(Stranger(CharacterControlType.Monster), player);

        nameplate.ChangePick(false, true);

        AssertShows(nameplate, isNamed: true, isBarred: true);
    }

    [TestCase]
    public void The_own_character_and_the_own_ship_have_the_own_relation_in_a_team()
    {
        var player = Member(PlayerWorldId);

        AssertThat(AddNameplate(player, player).Relation).IsEqual(NameplateRelation.Own);
        AssertThat(AddNameplate(Ship(ShipWorldId, PlayerWorldId), player).Relation).IsEqual(NameplateRelation.Own);
    }

    [TestCase]
    public void A_team_mate_keeps_the_team_relation_and_strangers_have_the_enemy_relation_while_the_pk_flag_is_on()
    {
        var player = Member(PlayerWorldId) with { PlayerKilling = PlayerKillingFlags.Map };

        AssertThat(AddNameplate(Member(TeamMateWorldId), player).Relation).IsEqual(NameplateRelation.Team);
        AssertThat(AddNameplate(Stranger(CharacterControlType.Player), player).Relation)
            .IsEqual(NameplateRelation.Enemy);
        AssertThat(AddNameplate(Ship(ShipWorldId, StrangerWorldId), player).Relation)
            .IsEqual(NameplateRelation.Enemy);
    }

    [TestCase]
    public void A_guild_mate_has_the_enemy_relation_only_while_the_guild_flag_is_on()
    {
        var player = Solo() with { PlayerKilling = PlayerKillingFlags.Map, GuildId = GuildId };
        var guildMate = Stranger(CharacterControlType.Player) with { GuildId = GuildId };
        var nameplate = AddNameplate(guildMate, player);

        AssertThat(nameplate.Relation).IsEqual(NameplateRelation.Player);

        nameplate.ChangePlayer(player with { PlayerKilling = PlayerKillingFlags.Map | PlayerKillingFlags.Guild },
            null);

        AssertThat(nameplate.Relation).IsEqual(NameplateRelation.Enemy);
    }

    [TestCase]
    public void At_sea_the_enemy_relation_reads_the_flags_of_the_ship()
    {
        var player = Solo();
        var flaggedShip = Ship(ShipWorldId, PlayerWorldId) with { PlayerKilling = PlayerKillingFlags.Map };
        var nameplate = AddNameplate(Ship(ShipWorldId + 1, StrangerWorldId), player);

        nameplate.ChangePlayer(player, flaggedShip);

        AssertThat(nameplate.Relation).IsEqual(NameplateRelation.Enemy);

        nameplate.ChangePlayer(player with { PlayerKilling = PlayerKillingFlags.Map },
            Ship(ShipWorldId, PlayerWorldId));

        AssertThat(nameplate.Relation).IsEqual(NameplateRelation.Player);
    }

    [TestCase]
    public void At_sea_the_team_relation_reads_the_team_leader_of_the_ship()
    {
        var player = Solo();
        var ship = Ship(ShipWorldId, PlayerWorldId);
        var member = Stranger(CharacterControlType.Player) with { TeamLeaderId = StrangerWorldId };
        var nameplate = AddNameplate(member, player);

        nameplate.ChangePlayer(player, ship with { TeamLeaderId = StrangerWorldId });

        AssertThat(nameplate.Relation).IsEqual(NameplateRelation.Team);

        nameplate.ChangePlayer(player with { TeamLeaderId = StrangerWorldId }, ship);

        AssertThat(nameplate.Relation).IsEqual(NameplateRelation.Player);
    }

    [TestCase(CharacterControlType.Player, NameplateRelation.Player)]
    [TestCase(CharacterControlType.Npc, NameplateRelation.Npc)]
    [TestCase(CharacterControlType.Monster, NameplateRelation.Monster)]
    [TestCase(CharacterControlType.PlayerPet, NameplateRelation.Player)]
    [TestCase(CharacterControlType.MonsterTree, NameplateRelation.Resource)]
    [TestCase(CharacterControlType.MonsterMine, NameplateRelation.Resource)]
    [TestCase(CharacterControlType.MonsterFish, NameplateRelation.Resource)]
    [TestCase(CharacterControlType.MonsterDeadShip, NameplateRelation.Resource)]
    [TestCase(CharacterControlType.MonsterRepairable, NameplateRelation.Resource)]
    public void A_character_outside_the_team_has_the_relation_of_its_control_type(
        CharacterControlType controlType, NameplateRelation relation)
    {
        var player = Solo();

        AssertThat(AddNameplate(Stranger(controlType), player).Relation).IsEqual(relation);
    }

    [TestCase]
    public void A_stranger_shows_its_states_only_while_it_is_hovered_or_attacked()
    {
        var player = Solo();
        var nameplate = AddNameplate(Stranger(CharacterControlType.Monster), player);

        GiveState(nameplate);

        AssertThat(nameplate.StateIconLine.Visible).IsFalse();

        nameplate.ChangePick(true, false);

        AssertThat(nameplate.StateIconLine.Visible).IsTrue();

        nameplate.ChangePick(false, true);

        AssertThat(nameplate.StateIconLine.Visible).IsFalse();
    }

    [TestCase]
    public void With_the_show_all_key_held_strangers_and_team_mates_show_their_states()
    {
        var player = Member(PlayerWorldId);
        var stranger = AddNameplate(Stranger(CharacterControlType.Monster), player);
        var teamMate = AddNameplate(Member(TeamMateWorldId), player);

        foreach (var nameplate in new[] { stranger, teamMate })
        {
            GiveState(nameplate);
            nameplate.ChangeNameKeys(true, false);

            AssertThat(nameplate.StateIconLine.Visible).IsTrue();
        }
    }

    [TestCase]
    public void The_own_character_and_an_npc_show_no_states()
    {
        var player = Member(PlayerWorldId);
        var own = AddNameplate(player, player);
        var npc = AddNameplate(Npc(), player);

        foreach (var nameplate in new[] { own, npc })
        {
            GiveState(nameplate);
            nameplate.ChangeNameKeys(true, false);
            nameplate.ChangePick(true, false);

            AssertThat(nameplate.StateIconLine.Visible).IsFalse();
        }
    }

    [TestCase]
    public void A_hovered_seller_shows_its_sign_and_name_but_no_hp_bar_and_no_states()
    {
        var player = Solo();
        var nameplate = AddNameplate(Stranger(CharacterControlType.Player), player);

        GiveStates(nameplate, [
            new CharacterSkillState(StateId, 1, TimeSpan.FromSeconds(30)),
            new CharacterSkillState(SetStallStateId, 1),
        ]);
        nameplate.ChangePick(true, false);

        AssertThat(nameplate.StallSignLine.Visible).IsTrue();
        AssertThat(nameplate.NameLabel.Visible).IsTrue();
        AssertThat(nameplate.BarGroup.Visible).IsFalse();
        AssertThat(nameplate.StateIconLine.Visible).IsFalse();
    }

    private static void AssertShows(Nameplate nameplate, bool isNamed, bool isBarred)
    {
        AssertThat(nameplate.NameLabel.Visible).IsEqual(isNamed);
        AssertThat(nameplate.BarGroup.Visible || nameplate.ShipBar.Visible).IsEqual(isBarred);
    }

    private static void GiveState(Nameplate nameplate)
    {
        GiveStates(nameplate, [new CharacterSkillState(StateId, 1, TimeSpan.FromSeconds(30))]);
    }

    private static void GiveStates(Nameplate nameplate, CharacterSkillState[] states)
    {
        var list = new SkillStateList(new SkillStateTable([
            new SkillStateEntry { Id = StateId, Name = "Cripple", LevelIconPaths = ["icons/cripple.png"] },
            new SkillStateEntry { Id = SetStallStateId, Name = "Set Stall", LevelIconPaths = ["icons/stall.png"] },
        ]));

        list.Change(states, SkillStateListType.Full, DateTime.UtcNow);
        nameplate.SetSkillStates(list, new TextureCache(new TextureReader(new ResourceContentSource("res://"))));
    }

    private static CharacterState Solo()
    {
        return Stranger(CharacterControlType.Player) with { WorldId = PlayerWorldId, OwnerId = PlayerWorldId };
    }

    private static CharacterState Member(uint worldId)
    {
        return CreateCharacter(worldId, $"Character {worldId}", null) with { TeamLeaderId = LeaderWorldId };
    }

    private static CharacterState Stranger(CharacterControlType controlType)
    {
        return CreateCharacter(StrangerWorldId, $"Character {StrangerWorldId}", null) with
        {
            ControlType = controlType
        };
    }

    private static CharacterState Npc()
    {
        return CreateCharacter(NpcWorldId, "Harbor Master", null) with { ControlType = CharacterControlType.Npc };
    }

    private static CharacterState Ship(uint worldId, uint ownerId, uint teamLeaderId = 0)
    {
        return CreateCharacter(worldId, "Black Pearl", new ShipLook(1, 2, 3)) with
        {
            OwnerId = ownerId,
            OwnerName = $"Character {ownerId}",
            TeamLeaderId = teamLeaderId
        };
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

        nameplate.Setup(target, 0f, character, player, new Localizer("en"));

        Tree.Root.AddChild(nameplate);

        return nameplate;
    }
}
