using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Tests.Features.Characters;

public class CharacterStateTests
{
    private const uint PlayerWorldId = 1;

    private const uint LeaderWorldId = 4;

    private const uint ShipWorldId = 2147483656;

    [Test]
    public void Only_the_character_with_its_own_team_leader_id_is_a_team_leader()
    {
        Assert.That(CreateCharacter(LeaderWorldId, LeaderWorldId).IsTeamLeader, Is.True);
        Assert.That(CreateCharacter(5, LeaderWorldId).IsTeamLeader, Is.False);
        Assert.That(CreateCharacter(PlayerWorldId).IsTeamLeader, Is.False);
    }

    [TestCase(5, 0x2000, true)]
    [TestCase(5, 0x3FFF, true)]
    [TestCase(5, 0x1FFF, false)]
    [TestCase(0, 0x2000, false)]
    public void Only_a_character_in_a_guild_with_the_leader_mark_bit_has_the_guild_leader_mark(int guildId,
        int permission, bool hasMark)
    {
        var character = CreateCharacter(5) with { GuildId = guildId, GuildPermission = permission };

        Assert.That(character.HasGuildLeaderMark, Is.EqualTo(hasMark));
    }

    [Test]
    public void The_ship_of_a_team_leader_is_a_team_leader()
    {
        var ship = CreateCharacter(ShipWorldId, LeaderWorldId) with { OwnerId = LeaderWorldId };

        Assert.That(ship.IsTeamLeader, Is.True);
    }

    [Test]
    public void A_character_with_the_team_leader_of_the_player_is_a_team_mate()
    {
        var player = CreateCharacter(PlayerWorldId, LeaderWorldId);

        Assert.That(CreateCharacter(5, LeaderWorldId).IsTeamMateOf(player), Is.True);
        Assert.That(CreateCharacter(6, 6).IsTeamMateOf(player), Is.False);
    }

    [Test]
    public void Nobody_is_a_team_mate_of_a_player_outside_a_team()
    {
        var player = CreateCharacter(PlayerWorldId);

        Assert.That(CreateCharacter(5).IsTeamMateOf(player), Is.False);
    }

    [Test]
    public void The_player_owns_its_own_character_and_its_ship()
    {
        var player = CreateCharacter(PlayerWorldId);
        var ship = CreateCharacter(ShipWorldId) with { OwnerId = PlayerWorldId };

        Assert.That(player.IsOwnedBy(player), Is.True);
        Assert.That(ship.IsOwnedBy(player), Is.True);
        Assert.That(CreateCharacter(5).IsOwnedBy(player), Is.False);
    }

    [Test]
    public void The_player_name_of_a_ship_is_the_name_of_its_captain_and_else_the_own_name()
    {
        var character = CreateCharacter(5) with { OwnerName = "Captain" };
        var ship = character with { Name = "Seawind", ShipLook = new ShipLook(1, 0, 0) };

        Assert.That(ship.PlayerName, Is.EqualTo("Captain"));
        Assert.That(character.PlayerName, Is.EqualTo("Character 5"));
    }

    [TestCase(CharacterControlType.Npc, true)]
    [TestCase(CharacterControlType.Player, false)]
    [TestCase(CharacterControlType.Monster, false)]
    public void Only_the_npc_control_type_is_an_npc(CharacterControlType controlType, bool isNpc)
    {
        var character = CreateCharacter(5) with { ControlType = controlType };

        Assert.That(character.IsNpc, Is.EqualTo(isNpc));
    }

    private static CharacterState CreateCharacter(uint worldId, uint teamLeaderId = 0)
    {
        return new CharacterState(worldId, CharacterControlType.Player, 1, $"Character {worldId}", Vector2.Zero, 0, 0,
            teamLeaderId, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 0, 0f, null, null,
            worldId, $"Character {worldId}");
    }
}
