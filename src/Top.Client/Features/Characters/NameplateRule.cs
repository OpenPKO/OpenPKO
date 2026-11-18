using System.Collections.Generic;
using Top.Client.Features.Skills;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Characters;

// TODO: a published side id adds the side and faction branch between the team branch and the default.
public readonly record struct NameplateRule(
    CharacterState Player,
    bool IsShowAllNamesHeld,
    bool IsShowTeamNamesHeld,
    uint? HoveredId = null,
    uint? AttackedId = null,
    IReadOnlySet<uint>? MarkedIds = null,
    CharacterState? MainCharacter = null)
{
    public bool ShouldShowName(CharacterState character)
    {
        if (IsShowAllNamesHeld || IsPicked(character))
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
        if (IsPicked(character) || IsShowAllNamesHeld)
        {
            return !IsNpc(character);
        }

        if (IsShowTeamNamesHeld)
        {
            return IsTeamLeader(character);
        }

        return IsOwnCharacter(character) || IsTeamMate(character);
    }

    public bool ShouldShowStates(CharacterState character)
    {
        return (IsShowAllNamesHeld || character.WorldId == HoveredId || character.WorldId == AttackedId)
               && !IsOwnCharacter(character) && !IsNpc(character);
    }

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

        if (CastCheck.IsPlayerKillingEnemy(MainCharacter ?? Player, character))
        {
            return NameplateRelation.Enemy;
        }

        if (CastCheck.FindLifeTarget(character.ControlType) is not null)
        {
            return NameplateRelation.Resource;
        }

        return character.ControlType switch
        {
            CharacterControlType.Npc => NameplateRelation.Npc,
            CharacterControlType.Monster => NameplateRelation.Monster,
            _ => NameplateRelation.Player
        };
    }

    public static bool IsTeamLeader(CharacterState character)
    {
        return character.TeamLeaderId != 0 && character.TeamLeaderId == character.OwnerId;
    }

    private static bool IsNpc(CharacterState character)
    {
        return character.ControlType == CharacterControlType.Npc;
    }

    private bool IsPicked(CharacterState character)
    {
        return character.WorldId == HoveredId || character.WorldId == AttackedId
                                               || MarkedIds?.Contains(character.WorldId) == true;
    }

    private bool IsOwnCharacter(CharacterState character)
    {
        return character.OwnerId == Player.WorldId;
    }

    private bool IsTeamMate(CharacterState character)
    {
        return Player.TeamLeaderId != 0 && character.TeamLeaderId == Player.TeamLeaderId;
    }
}
