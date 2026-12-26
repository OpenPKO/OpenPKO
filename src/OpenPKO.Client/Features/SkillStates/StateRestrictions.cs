using System.Linq;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.SkillStates;

public class StateRestrictions(SkillStateList states)
{
    public bool CanWalk => Allows(StateRestriction.Move);

    public bool CanAttack => Allows(StateRestriction.Attack);

    public bool CanUseSkills => Allows(StateRestriction.Skill);

    public bool CanUseItems => Allows(StateRestriction.UseItem);

    public bool CanTalkToNpcs => Allows(StateRestriction.NpcDialog);

    private bool Allows(StateRestriction restriction)
    {
        return !states.States.Any(state => state.Entry.Restrictions.Contains(restriction));
    }
}
