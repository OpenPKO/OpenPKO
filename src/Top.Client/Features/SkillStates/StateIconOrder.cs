using System.Collections.Generic;
using System.Linq;

namespace Top.Client.Features.SkillStates;

public class StateIconOrder
{
    private List<SkillState> _states = [];

    public IReadOnlyList<SkillState> Helpful => _states.Where(state => !state.Entry.IsHarmful).ToList();

    public IReadOnlyList<SkillState> Harmful => _states.Where(state => state.Entry.IsHarmful).ToList();

    public static IReadOnlyList<SkillState> SelectPlateStates(IEnumerable<SkillState> states)
    {
        return states.Where(HasIcon).OrderBy(state => !state.Entry.IsHarmful).ToList();
    }

    public static IReadOnlyList<SkillState> SelectPartyStates(IEnumerable<SkillState> states)
    {
        return states.Where(state => HasIcon(state) && state.Entry.IsHarmful).ToList();
    }

    public void Change(IReadOnlyList<SkillState> states)
    {
        var shown = states.Where(HasIcon).ToList();

        _states =
        [
            .. _states.Select(kept => shown.Find(state => state.Id == kept.Id)).OfType<SkillState>(),
            .. shown.Where(state => !_states.Exists(kept => kept.Id == state.Id)),
        ];
    }

    private static bool HasIcon(SkillState state)
    {
        return state.IconPath != null;
    }
}
