using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.Messages.Play.Data;
using Top.Contracts.Tables.Skills;

namespace Top.Client.Features.SkillStates;

public partial class SkillStateLook : Node
{
    private const int EnergyShieldStateId = 83;

    private readonly Dictionary<int, EffectPlay> _effects = [];

    private Character _character = null!;

    public static SkillStateLook Create(Character character)
    {
        var look = new SkillStateLook { Name = nameof(SkillStateLook), _character = character };

        character.SkillStates.Changed += look.FollowStates;

        return look;
    }

    private void FollowStates(SkillStateChange change)
    {
        foreach (var state in change.Removed)
        {
            StopEffect(state.Id);
        }

        foreach (var state in change.Added)
        {
            StartEffect(state);
        }

        var states = _character.SkillStates.States;
        var opacity = _character.Entry.Body?.Opacity ?? 1f;

        _character.SetTransparency(states.Any(state => state.Entry.Visibility == StateVisibility.Hidden)
            ? 1f - (opacity / 2f)
            : 0f);
        _character.Nameplate.IsManaBarShown = _character.State.ControlType == CharacterControlType.Player
                                              && states.Any(state => state.Id == EnergyShieldStateId);
    }

    private async void StartEffect(SkillState state)
    {
        if (state.Entry.Effect is not { } effect)
        {
            return;
        }

        var play = new EffectPlay();

        _effects[state.Id] = play;

        var id = await _character.PlayEffect(effect.EffectId, effect.Dummy ?? Character.NoDummy, loops: true);

        if (id is not { } started)
        {
            return;
        }

        if (play.IsStopped)
        {
            _character.StopEffect(started);
        }
        else
        {
            play.Id = started;
        }
    }

    private void StopEffect(int stateId)
    {
        if (!_effects.Remove(stateId, out var play))
        {
            return;
        }

        play.IsStopped = true;

        if (play.Id is { } id)
        {
            _character.StopEffect(id);
        }
    }

    private class EffectPlay
    {
        public int? Id;

        public bool IsStopped;
    }
}
