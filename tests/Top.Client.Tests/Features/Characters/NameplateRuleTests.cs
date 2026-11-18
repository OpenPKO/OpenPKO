using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Top.Client.Features.Characters;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Tests.Features.Characters
{
    public class NameplateRuleTests
    {
        private const uint PlayerWorldId = 1;

        private const uint NpcWorldId = 2952800458;

        private const uint LeaderWorldId = 4;

        private const uint OtherWorldId = 7;

        private const uint ShipWorldId = 2147483656;

        private const int GuildId = 7;

        private static readonly CharacterState Player = CreateCharacter(PlayerWorldId, CharacterControlType.Player);

        [Test]
        public void An_npc_is_named_with_no_key_held()
        {
            var rule = new NameplateRule(Player, false, false);
            var npc = CreateCharacter(NpcWorldId, CharacterControlType.Npc);

            Assert.That(rule.ShouldShowName(npc), Is.True);
        }

        [Test]
        public void The_players_own_character_is_named_and_barred_with_no_key_held()
        {
            var rule = new NameplateRule(Player, false, false);

            Assert.That(rule.ShouldShowName(Player), Is.True);
            Assert.That(rule.ShouldShowHealth(Player), Is.True);
        }

        [TestCase(CharacterControlType.Player)]
        [TestCase(CharacterControlType.Monster)]
        public void Another_character_is_not_named_with_no_key_held(CharacterControlType controlType)
        {
            var rule = new NameplateRule(Player, false, false);
            var other = CreateCharacter(OtherWorldId, controlType);

            Assert.That(rule.ShouldShowName(other), Is.False);
            Assert.That(rule.ShouldShowHealth(other), Is.False);
        }

        [TestCase(CharacterControlType.Player)]
        [TestCase(CharacterControlType.Npc)]
        [TestCase(CharacterControlType.Monster)]
        public void Every_character_is_named_with_the_show_all_key_held(CharacterControlType controlType)
        {
            var rule = new NameplateRule(Player, true, false);
            var other = CreateCharacter(OtherWorldId, controlType);

            Assert.That(rule.ShouldShowName(other), Is.True);
            Assert.That(rule.ShouldShowName(Player), Is.True);
        }

        [TestCase(CharacterControlType.Player, true)]
        [TestCase(CharacterControlType.Npc, false)]
        [TestCase(CharacterControlType.Monster, true)]
        public void Every_character_but_an_npc_is_barred_with_the_show_all_key_held(
            CharacterControlType controlType, bool isBarred)
        {
            var rule = new NameplateRule(Player, true, false);
            var other = CreateCharacter(OtherWorldId, controlType);

            Assert.That(rule.ShouldShowHealth(other), Is.EqualTo(isBarred));
        }

        [Test]
        public void A_team_leader_is_named_and_barred_with_the_show_team_key_held()
        {
            var rule = new NameplateRule(Player, false, true);
            var leader = CreateCharacter(LeaderWorldId, CharacterControlType.Player, LeaderWorldId);

            Assert.That(rule.ShouldShowName(leader), Is.True);
            Assert.That(rule.ShouldShowHealth(leader), Is.True);
        }

        [Test]
        public void Nobody_but_a_team_leader_is_named_with_the_show_team_key_held()
        {
            var rule = new NameplateRule(Player, false, true);
            var member = CreateCharacter(5, CharacterControlType.Player, LeaderWorldId);
            var npc = CreateCharacter(NpcWorldId, CharacterControlType.Npc);

            Assert.That(rule.ShouldShowName(member), Is.False);
            Assert.That(rule.ShouldShowName(npc), Is.False);
            Assert.That(rule.ShouldShowName(Player), Is.False);
            Assert.That(rule.ShouldShowHealth(Player), Is.False);
        }

        [Test]
        public void A_team_mate_is_named_and_barred_while_the_player_is_in_a_team()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId);
            var rule = new NameplateRule(player, false, false);
            var teamMate = CreateCharacter(5, CharacterControlType.Player, LeaderWorldId);

            Assert.That(rule.ShouldShowName(teamMate), Is.True);
            Assert.That(rule.ShouldShowHealth(teamMate), Is.True);
        }

        [Test]
        public void Only_an_npc_outside_the_team_is_named_while_the_player_is_in_a_team()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId);
            var rule = new NameplateRule(player, false, false);
            var stranger = CreateCharacter(6, CharacterControlType.Player, 6);
            var npc = CreateCharacter(NpcWorldId, CharacterControlType.Npc);

            Assert.That(rule.ShouldShowName(stranger), Is.False);
            Assert.That(rule.ShouldShowHealth(stranger), Is.False);
            Assert.That(rule.ShouldShowName(npc), Is.True);
            Assert.That(rule.ShouldShowHealth(npc), Is.False);
        }

        [TestCase(CharacterControlType.Player)]
        [TestCase(CharacterControlType.Monster)]
        public void The_hovered_character_is_named_and_barred_with_no_key_held(CharacterControlType controlType)
        {
            var other = CreateCharacter(OtherWorldId, controlType);
            var rule = new NameplateRule(Player, false, false, HoveredId: OtherWorldId);

            Assert.That(rule.ShouldShowName(other), Is.True);
            Assert.That(rule.ShouldShowHealth(other), Is.True);
        }

        [Test]
        public void The_hovered_npc_is_named_and_not_barred()
        {
            var npc = CreateCharacter(NpcWorldId, CharacterControlType.Npc);
            var rule = new NameplateRule(Player, false, false, HoveredId: NpcWorldId);

            Assert.That(rule.ShouldShowName(npc), Is.True);
            Assert.That(rule.ShouldShowHealth(npc), Is.False);
        }

        [Test]
        public void The_attacked_monster_is_named_and_barred_with_the_show_team_key_held()
        {
            var monster = CreateCharacter(OtherWorldId, CharacterControlType.Monster);
            var rule = new NameplateRule(Player, false, true, AttackedId: OtherWorldId);

            Assert.That(rule.ShouldShowName(monster), Is.True);
            Assert.That(rule.ShouldShowHealth(monster), Is.True);
        }

        [Test]
        public void A_monster_in_the_area_marker_is_named_and_barred()
        {
            var monster = CreateCharacter(OtherWorldId, CharacterControlType.Monster);
            var rule = new NameplateRule(Player, false, false, MarkedIds: new HashSet<uint> { OtherWorldId });

            Assert.That(rule.ShouldShowName(monster), Is.True);
            Assert.That(rule.ShouldShowHealth(monster), Is.True);
        }

        [Test]
        public void A_monster_that_is_not_hovered_and_not_attacked_is_not_named()
        {
            var monster = CreateCharacter(OtherWorldId, CharacterControlType.Monster);
            var rule = new NameplateRule(Player, false, false, HoveredId: 5, AttackedId: 6);

            Assert.That(rule.ShouldShowName(monster), Is.False);
            Assert.That(rule.ShouldShowHealth(monster), Is.False);
        }

        [Test]
        public void The_players_own_character_has_the_own_relation_in_a_team()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId);
            var rule = new NameplateRule(player, false, false);

            Assert.That(rule.RelationOf(player), Is.EqualTo(NameplateRelation.Own));
        }

        [Test]
        public void A_team_mate_has_the_team_relation()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId);
            var rule = new NameplateRule(player, false, false);
            var teamMate = CreateCharacter(5, CharacterControlType.Player, LeaderWorldId);

            Assert.That(rule.RelationOf(teamMate), Is.EqualTo(NameplateRelation.Team));
        }

        [Test]
        public void A_pk_enemy_has_the_enemy_relation_and_a_party_member_keeps_the_team_relation()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId) with
            {
                PlayerKilling = PlayerKillingFlags.Map,
            };
            var rule = new NameplateRule(player, false, false);

            Assert.That(rule.RelationOf(CreateCharacter(OtherWorldId, CharacterControlType.Player)),
                Is.EqualTo(NameplateRelation.Enemy));
            Assert.That(rule.RelationOf(CreateShip(ShipWorldId, OtherWorldId)), Is.EqualTo(NameplateRelation.Enemy));
            Assert.That(rule.RelationOf(CreateCharacter(5, CharacterControlType.Player, LeaderWorldId)),
                Is.EqualTo(NameplateRelation.Team));
        }

        [Test]
        public void A_guild_mate_has_the_player_relation_while_the_guild_flag_is_off()
        {
            var player = Player with { PlayerKilling = PlayerKillingFlags.Map, GuildId = GuildId };
            var guildMate = CreateCharacter(OtherWorldId, CharacterControlType.Player) with { GuildId = GuildId };

            Assert.That(new NameplateRule(player, false, false).RelationOf(guildMate),
                Is.EqualTo(NameplateRelation.Player));
            var guildFlaggedPlayer = player with { PlayerKilling = PlayerKillingFlags.Map | PlayerKillingFlags.Guild };
            Assert.That(new NameplateRule(guildFlaggedPlayer, false, false).RelationOf(guildMate),
                Is.EqualTo(NameplateRelation.Enemy));
        }

        [Test]
        public void At_sea_the_enemy_relation_reads_the_flags_of_the_ship()
        {
            var flaggedShip = CreateShip(ShipWorldId, PlayerWorldId) with { PlayerKilling = PlayerKillingFlags.Map };
            var otherShip = CreateShip(ShipWorldId + 1, OtherWorldId);
            var flaggedPlayer = Player with { PlayerKilling = PlayerKillingFlags.Map };

            Assert.That(new NameplateRule(Player, false, false, MainCharacter: flaggedShip).RelationOf(otherShip),
                Is.EqualTo(NameplateRelation.Enemy));
            Assert.That(new NameplateRule(flaggedPlayer, false, false, MainCharacter: CreateShip(ShipWorldId,
                PlayerWorldId)).RelationOf(otherShip), Is.EqualTo(NameplateRelation.Player));
        }

        [TestCase(CharacterControlType.Player, NameplateRelation.Player)]
        [TestCase(CharacterControlType.Npc, NameplateRelation.Npc)]
        [TestCase(CharacterControlType.Monster, NameplateRelation.Monster)]
        [TestCase(CharacterControlType.PlayerPet, NameplateRelation.Player)]
        public void A_character_outside_the_team_has_the_relation_of_its_control_type(
            CharacterControlType controlType, NameplateRelation relation)
        {
            var rule = new NameplateRule(Player, false, false);
            var other = CreateCharacter(OtherWorldId, controlType);

            Assert.That(rule.RelationOf(other), Is.EqualTo(relation));
        }

        [TestCase(CharacterControlType.MonsterTree)]
        [TestCase(CharacterControlType.MonsterMine)]
        [TestCase(CharacterControlType.MonsterFish)]
        [TestCase(CharacterControlType.MonsterDeadShip)]
        [TestCase(CharacterControlType.MonsterRepairable)]
        public void A_resource_and_a_building_have_the_resource_relation(CharacterControlType controlType)
        {
            var rule = new NameplateRule(Player, false, false);
            var resource = CreateCharacter(OtherWorldId, controlType);

            Assert.That(rule.RelationOf(resource), Is.EqualTo(NameplateRelation.Resource));
        }

        [Test]
        public void Only_the_character_with_its_own_team_leader_id_is_a_team_leader()
        {
            var leader = CreateCharacter(LeaderWorldId, CharacterControlType.Player, LeaderWorldId);
            var member = CreateCharacter(5, CharacterControlType.Player, LeaderWorldId);

            Assert.That(NameplateRule.IsTeamLeader(leader), Is.True);
            Assert.That(NameplateRule.IsTeamLeader(member), Is.False);
            Assert.That(NameplateRule.IsTeamLeader(Player), Is.False);
        }

        [Test]
        public void The_players_own_ship_is_the_own_relation_and_named_and_barred_with_no_key_held()
        {
            var rule = new NameplateRule(Player, false, false);
            var ship = CreateShip(ShipWorldId, PlayerWorldId);

            Assert.That(rule.RelationOf(ship), Is.EqualTo(NameplateRelation.Own));
            Assert.That(rule.ShouldShowName(ship), Is.True);
            Assert.That(rule.ShouldShowHealth(ship), Is.True);
        }

        [Test]
        public void The_ship_of_another_player_is_the_player_relation()
        {
            var rule = new NameplateRule(Player, false, false);
            var ship = CreateShip(ShipWorldId, OtherWorldId);

            Assert.That(rule.RelationOf(ship), Is.EqualTo(NameplateRelation.Player));
        }

        [Test]
        public void The_ship_of_a_team_leader_is_a_team_leader()
        {
            var ship = CreateShip(ShipWorldId, LeaderWorldId, LeaderWorldId);

            Assert.That(NameplateRule.IsTeamLeader(ship), Is.True);
        }

        [TestCase(CharacterControlType.Player)]
        [TestCase(CharacterControlType.Monster)]
        public void The_hovered_and_the_attacked_character_show_their_states(CharacterControlType controlType)
        {
            var other = CreateCharacter(OtherWorldId, controlType);

            Assert.That(new NameplateRule(Player, false, false, HoveredId: OtherWorldId).ShouldShowStates(other),
                Is.True);
            Assert.That(new NameplateRule(Player, false, false, AttackedId: OtherWorldId).ShouldShowStates(other),
                Is.True);
        }

        [Test]
        public void Show_all_names_shows_the_states_of_strangers_and_team_mates()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId);
            var teamMate = CreateCharacter(5, CharacterControlType.Player, LeaderWorldId);
            var monster = CreateCharacter(OtherWorldId, CharacterControlType.Monster);
            var rule = new NameplateRule(player, true, false);

            Assert.That(rule.ShouldShowStates(monster), Is.True);
            Assert.That(rule.ShouldShowStates(teamMate), Is.True);
            Assert.That(new NameplateRule(player, false, false, HoveredId: 5).ShouldShowStates(teamMate), Is.True);
        }

        [Test]
        public void The_own_character_and_npcs_show_no_states()
        {
            var player = CreateCharacter(PlayerWorldId, CharacterControlType.Player, LeaderWorldId);
            var npc = CreateCharacter(NpcWorldId, CharacterControlType.Npc);

            Assert.That(new NameplateRule(player, true, false, HoveredId: PlayerWorldId).ShouldShowStates(player),
                Is.False);
            Assert.That(new NameplateRule(player, true, false, HoveredId: NpcWorldId).ShouldShowStates(npc),
                Is.False);
        }

        [Test]
        public void A_marked_character_shows_no_states()
        {
            var monster = CreateCharacter(OtherWorldId, CharacterControlType.Monster);
            var marked = new HashSet<uint> { OtherWorldId };

            Assert.That(new NameplateRule(Player, false, false, MarkedIds: marked).ShouldShowStates(monster),
                Is.False);
        }

        private static CharacterState CreateCharacter(uint worldId, CharacterControlType controlType,
            uint teamLeaderId = 0)
        {
            return new CharacterState(worldId, controlType, 1, $"Character {worldId}", Vector2.Zero, 0, 0,
                teamLeaderId, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 0, 0f, null, null,
                worldId, $"Character {worldId}");
        }

        private static CharacterState CreateShip(uint worldId, uint ownerId, uint teamLeaderId = 0)
        {
            return CreateCharacter(worldId, CharacterControlType.Player, teamLeaderId) with
            {
                OwnerId = ownerId,
                OwnerName = $"Character {ownerId}"
            };
        }
    }
}
