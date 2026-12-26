using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class ParticleEffectPlayback : EffectPlayback
{
    private readonly ParticleSystemPlayback[] _systems;

    private readonly List<HitEffectEvent> _hits = [];

    private readonly List<EffectDecal> _decals = [];

    public ParticleEffectPlayback(ParticleEffectDefinition effect, bool loops, Vector3 emitterPosition,
        IRandomSource random, Func<DrawKey, EffectBatch> findBatch, Vector3? scale = null, float? alpha = null,
        bool stripsLoop = false, float? yaw = null, bool repeatsUntilPlayTime = false)
    {
        var longestPlayTime = effect.Systems.Select(system => system.PlayTime).DefaultIfEmpty().Max();

        _systems = effect.Systems
            .Select(system => new ParticleSystemPlayback(system, loops, repeatsUntilPlayTime, emitterPosition,
                random, findBatch, _hits, _decals, longestPlayTime, yaw)
            {
                Scale = scale ?? Vector3.One,
                Alpha = alpha,
            })
            .ToArray();
        Strips = effect.Strips.Select(strip => new StripPlayback(strip, stripsLoop)).ToArray();
        UsesSegment = effect.Systems.Any(system => system.OriginKind == OriginKind.Segment);
    }

    public IReadOnlyList<StripPlayback> Strips { get; }

    public bool UsesSegment { get; }

    public EmitterSegment? Segment { get; set; }

    public bool IsBound { get; init; }

    public Basis Direction { get; set; } = Basis.Identity;

    public override bool Step(float delta, in Transform3D emitter, in Basis board, IRandomSource random,
        ITerrain? terrain)
    {
        _decals.Clear();

        var isStripPlaying = false;

        for (var i = 0; i < Strips.Count; i++)
        {
            isStripPlaying |= Strips[i].Step(delta);
        }

        var isPlaying = isStripPlaying;
        Basis? dummyBasis = IsBound ? emitter.Basis : null;

        foreach (var system in _systems)
        {
            isPlaying |= system.Update(delta, emitter.Origin, dummyBasis, random, terrain, Segment);
        }

        if (!isPlaying)
        {
            return false;
        }

        isPlaying = isStripPlaying;

        foreach (var system in _systems)
        {
            isPlaying |= system.Draw(delta, board, dummyBasis, Direction, random);
        }

        return isPlaying;
    }

    public override void MoveHits(List<HitEffectEvent> hits)
    {
        hits.AddRange(_hits);
        _hits.Clear();
    }

    public override void AddShownStrips(List<StripPlayback> strips)
    {
        for (var i = 0; i < Strips.Count; i++)
        {
            if (Strips[i].IsShown)
            {
                strips.Add(Strips[i]);
            }
        }
    }

    public override void AddShownDecals(List<EffectDecal> decals)
    {
        decals.AddRange(_decals);
    }

    public override void MergeBounds()
    {
        foreach (var system in _systems)
        {
            system.MergeBounds();
        }
    }

    public override void Release()
    {
        foreach (var system in _systems)
        {
            system.Release();
        }
    }
}
