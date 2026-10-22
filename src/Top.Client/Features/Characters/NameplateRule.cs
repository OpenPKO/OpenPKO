using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Characters;

// TODO: a published side id adds the side and faction branch between the team branch and the default.
// TODO: picking forces the plates of the hovered and the targeted character on.
public readonly record struct NameplateRule(
    CharacterState Player,
    bool IsShowAllNamesHeld,
    bool IsShowTeamNamesHeld)
{
    public bool ShouldShowName(CharacterState character)
    {
        if (IsShowAllNamesHeld)
        {
            return true;
        }

        if (IsShowTeamNamesHeld)
        {
            return IsTeamLeader(character);
        }

        return IsOwnCharacter(character) || IsTeamMate(character) || IsNpc(character);
    }

    public bool ShouldShowHealth(CharacterState character)
    {
        if (IsShowAllNamesHeld)
        {
            return !IsNpc(character);
        }

        if (IsShowTeamNamesHeld)
        {
            return IsTeamLeader(character);
        }

        return IsOwnCharacter(character) || IsTeamMate(character);
    }

    // TODO: a PK enemy gets its own relation, with the red name and the red ring on the level circle of the design.
    public NameplateRelation RelationOf(CharacterState character)
    {
        if (IsOwnCharacter(character))
        {
            return NameplateRelation.Own;
        }

        if (IsTeamMate(character))
        {
            return NameplateRelation.Team;
        }

        return character.ControlType switch
        {
            CharacterControlType.Npc => NameplateRelation.Npc,
            CharacterControlType.Monster => NameplateRelation.Monster,
            _ => NameplateRelation.Player
        };
    }

    // TODO: sailing compares the community id, because a boat's world id is not its owner's.
    public static bool IsTeamLeader(CharacterState character)
    {
        return character.TeamLeaderId != 0 && character.TeamLeaderId == character.WorldId;
    }

    private static bool IsNpc(CharacterState character)
    {
        return character.ControlType == CharacterControlType.Npc;
    }

    private bool IsOwnCharacter(CharacterState character)
    {
        return character.WorldId == Player.WorldId;
    }

    private bool IsTeamMate(CharacterState character)
    {
        return Player.TeamLeaderId != 0 && character.TeamLeaderId == Player.TeamLeaderId;
    }
}
