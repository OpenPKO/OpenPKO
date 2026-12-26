using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.SkillStates;

public partial class AreaStateLook : Node
{
    private static readonly Vector2 CellCentreOffset = new(1f, 1f);

    private readonly Dictionary<Vector2, List<int>> _cellEffects = [];

    private EffectRenderer _effectRenderer = null!;

    private Map _map = null!;

    private SkillStateTable _skillStateTable = null!;

    public static AreaStateLook Create(EffectRenderer effectRenderer, Map map, SkillStateTable skillStateTable)
    {
        return new AreaStateLook
        {
            Name = nameof(AreaStateLook),
            _effectRenderer = effectRenderer,
            _map = map,
            _skillStateTable = skillStateTable,
        };
    }

    public void ChangeCell(Vector2 cellCorner, IReadOnlyList<int> stateIds)
    {
        StopCell(cellCorner);

        var effectIds = stateIds
            .Select(stateId => _skillStateTable.TryGetById(stateId, out var entry) ? entry.AreaState?.EffectId : null)
            .OfType<int>()
            .Distinct()
            .ToArray();

        if (effectIds.Length == 0)
        {
            return;
        }

        var started = new List<int>();
        var emitter = new Transform3D(Basis.Identity, _map.Grid.GroundPointAt(cellCorner + CellCentreOffset));

        _cellEffects[cellCorner] = started;

        foreach (var effectId in effectIds)
        {
            StartEffect(cellCorner, started, effectId, emitter);
        }
    }

    public void StopAll()
    {
        foreach (var cellCorner in _cellEffects.Keys.ToArray())
        {
            StopCell(cellCorner);
        }
    }

    private async void StartEffect(Vector2 cellCorner, List<int> started, int effectId, Transform3D emitter)
    {
        if (await _effectRenderer.Start(effectId, emitter, loops: true) is not { } id)
        {
            return;
        }

        if (_cellEffects.TryGetValue(cellCorner, out var current) && current == started)
        {
            started.Add(id);
        }
        else
        {
            _effectRenderer.Manager.Stop(id);
        }
    }

    private void StopCell(Vector2 cellCorner)
    {
        if (!_cellEffects.Remove(cellCorner, out var started))
        {
            return;
        }

        foreach (var id in started)
        {
            _effectRenderer.Manager.Stop(id);
        }
    }
}
